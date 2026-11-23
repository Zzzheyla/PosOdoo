# Configura Odoo 20 para el POS (se ejecuta dentro del contenedor con "odoo shell").
# Lo llama scripts/instalar-desde-cero.ps1; no hace falta ejecutarlo a mano.
# Entradas (variables de entorno): POS_ANA_LOGIN, POS_ANA_PASS, POS_CARLOS_LOGIN, POS_CARLOS_PASS
# Salida: /tmp/posodoo-resultado.json (ids y API key de "Integración POS").
import datetime
import json
import os

E = os.environ
res = {}
company = env.company
Users = env['res.users'].with_context(no_reset_password=True)
GROUPS = 'group_ids' if 'group_ids' in Users._fields else 'groups_id'
lang = 'es_EC' if env['res.lang']._lang_get('es_EC') else 'en_US'


def log(msg):
    print('[configurar_pos] ' + msg, flush=True)


# --- Compañía: Ecuador y dólares (la localización l10n_ec ya lo deja así)
usd = env.ref('base.USD')
if not usd.active:
    usd.active = True
if company.currency_id != usd and not env['account.move'].search_count([]):
    company.currency_id = usd
log('Compania: %s, pais %s, moneda %s, plan contable %s' % (
    company.name, company.country_id.code, company.currency_id.name, company.chart_template))
if not company.chart_template:
    raise Exception('La compania no tiene plan contable de Ecuador (l10n_ec). Revise que la base se creo con --country EC.')


# --- Usuarios: Integración POS (dueño de la API key), Ana (administradora), Carlos (cajero)
def usuario(login, name, password, groups):
    vals = {'name': name, 'login': login, 'email': login, 'lang': lang,
            GROUPS: [(4, env.ref(g).id) for g in groups]}
    u = Users.search([('login', '=', login)], limit=1)
    if u:
        u.write(vals)
    else:
        u = Users.create(vals)
    if password:
        u.password = password
    return u


integ = usuario('integracion.pos@posodoo.local', 'Integración POS', None,
                ['point_of_sale.group_pos_manager', 'base.group_partner_manager'])
ana = usuario(E['POS_ANA_LOGIN'], 'Ana Administradora', E['POS_ANA_PASS'], ['point_of_sale.group_pos_manager'])
carlos = usuario(E['POS_CARLOS_LOGIN'], 'Carlos Cajero', E['POS_CARLOS_PASS'], ['point_of_sale.group_pos_user'])
env.ref('base.user_admin').lang = lang
res.update(integration_uid=integ.id, ana_uid=ana.id, carlos_uid=carlos.id)
log('Usuarios: integracion=%s ana=%s carlos=%s' % (integ.id, ana.id, carlos.id))

# API key de Integración POS (1 año). Se genera "como" ese usuario.
expira = datetime.datetime.now() + datetime.timedelta(days=365)
res['api_key'] = env['res.users.apikeys'].with_user(integ).sudo()._generate('rpc', 'PosOdoo backend', expira)
log('API key generada para Integracion POS (vence %s)' % expira.date())

# --- IVA 15 % de ventas, sin incluir en el precio
tax = env['account.chart.template'].ref('tax_vat_15_411_goods', raise_if_not_found=False)
if not tax:
    tax = env['account.tax'].search([('type_tax_use', '=', 'sale'), ('amount_type', '=', 'percent'),
                                     ('amount', '=', 15), ('company_id', '=', company.id)], order='sequence,id', limit=1)
if not tax:
    raise Exception('No se encontro el IVA 15% de ventas.')
if tax.price_include:
    tax.price_include_override = 'tax_excluded'
res['tax_id'] = tax.id
log('Impuesto: %s (id %s), incluido en precio: %s' % (tax.name, tax.id, tax.price_include))

# --- Categorías del POS (son los filtros segmentados del catálogo en el frontend)
categorias = {}
for nombre in ['Cuadernos', 'Escritura', 'Papel', 'Oficina', 'Arte']:
    cat = env['pos.category'].search([('name', '=', nombre)], limit=1) or env['pos.category'].create({'name': nombre})
    categorias[nombre] = cat.id
res['pos_category_ids'] = list(categorias.values())
log('Categorias POS: %s' % categorias)

# --- Productos del POS
productos = [
    ('PROD-001', 'Cuaderno universitario', 10.00, 'Cuadernos'),
    ('PROD-002', 'Bolígrafo azul', 15.00, 'Escritura'),
    ('PROD-003', 'Lápiz HB', 0.50, 'Escritura'),
    ('PROD-004', 'Borrador blanco', 0.75, 'Arte'),
    ('PROD-005', 'Resma de papel A4', 5.25, 'Papel'),
]
ids = []
for code, name, price, categoria in productos:
    vals = {'name': name, 'default_code': code, 'list_price': price, 'sale_ok': True,
            'available_in_pos': True, 'type': 'consu', 'taxes_id': [(6, 0, [tax.id])],
            'pos_categ_ids': [(6, 0, [categorias[categoria]])]}
    p = env['product.product'].search([('default_code', '=', code)], limit=1)
    if p:
        p.product_tmpl_id.write(vals)
    else:
        p = env['product.product'].create(vals)
    ids.append(p.id)
res['product_ids'] = ids
log('Productos: %s' % ids)

# --- Clientes: Consumidor final (lo trae l10n_ec) y un cliente de prueba con cédula
Partner = env['res.partner']
ec = env.ref('base.ec')
cf = Partner.search([('vat', '=', '9999999999999')], limit=1)
if not cf:
    cf = Partner.create({'name': 'Consumidor Final', 'vat': '9999999999999', 'country_id': ec.id, 'customer_rank': 1})
cliente = Partner.search([('vat', '=', '1710034065')], limit=1)
if not cliente:
    cliente = Partner.create({'name': 'Cliente Prueba API', 'vat': '1710034065', 'country_id': ec.id,
                              'customer_rank': 1, 'email': 'cliente.prueba@example.com'})
res.update(final_consumer_id=cf.id, test_customer_id=cliente.id)
log('Clientes: consumidor final=%s, cliente prueba=%s' % (cf.id, cliente.id))

# --- Caja (pos.config) con Efectivo y Tarjeta
Config = env['pos.config']
config = Config.search([('company_id', '=', company.id)], order='id', limit=1)
if not config:
    config = Config.browse(Config.load_onboarding_retail_scenario()['config_id'])
config = Config.browse(config.id)  # entorno nuevo (create() puede instalar módulos)
for pm in config.payment_method_ids:
    if pm.type == 'cash':
        pm.name = 'Efectivo'
    elif pm.type == 'bank':
        pm.name = 'Tarjeta'
pay_later = config.payment_method_ids.filtered(lambda m: m.type == 'pay_later')
if pay_later:
    config.payment_method_ids = [(3, m.id) for m in pay_later]
res['pos_config_id'] = config.id
res['payment_methods'] = [{'id': m.id, 'name': m.name, 'type': m.type} for m in config.payment_method_ids]
log('Caja: %s (id %s), pagos %s' % (config.name, config.id, res['payment_methods']))

# --- Abrir la caja (sesión) a nombre del administrador del POS
Session = env['pos.session']
session = Session.search([('config_id', '=', config.id), ('state', '!=', 'closed')], limit=1)
if not session:
    session = Session.create({'config_id': config.id, 'user_id': ana.id})
if session.state == 'opening_control':
    session.set_opening_control(0, '')
res['session_id'] = session.id
res['session_state'] = session.state
log('Sesion: %s (id %s) estado %s' % (session.name, session.id, session.state))

env.cr.commit()
with open('/tmp/posodoo-resultado.json', 'w', encoding='utf-8') as f:
    json.dump(res, f)
log('LISTO')
