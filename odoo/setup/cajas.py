# CAJAS REGISTRADORAS: cada cajero se asigna a una caja (pos.config) y sus ventas van a esa caja.
# Los clientes y productos se comparten entre todas las cajas. Es idempotente (se puede repetir).
#   - crea el campo "Cajeros asignados" en la caja (aparece en Punto de venta > Configuración > Cajas)
#   - deja 3 cajas con sesión abierta: Caja 1 (Carlos), Caja 2 (María Sánchez, la crea si no existe) y Caja 3 (Ana)
import os

def log(m):
    print('  [cajas] ' + m)

Users = env['res.users']
G = 'group_ids' if 'group_ids' in Users._fields else 'groups_id'

# --- 1. Campo "Cajeros asignados" en pos.config (campo manual de Odoo: lo lee la API por JSON-2)
if 'x_cajero_ids' not in env['pos.config']._fields:
    env['ir.model.fields'].create({
        'name': 'x_cajero_ids', 'field_description': 'Cajeros asignados',
        'model_id': env['ir.model']._get('pos.config').id, 'ttype': 'many2many', 'relation': 'res.users',
        'relation_table': 'pos_config_x_cajero_rel', 'column1': 'config_id', 'column2': 'user_id',
        'help': 'Usuarios que venden en esta caja. Un usuario sin caja asignada no puede vender; el administrador ve las ventas de todas.',
    })
    env.cr.commit()
    log('campo x_cajero_ids creado')
    print('REINICIAR')  # el registro de modelos debe recargarse antes de seguir
    raise SystemExit(0)

# --- 2. Mostrar el campo en la ficha de la caja
View = env['ir.ui.view']
if not View.search([('name', '=', 'posodoo.pos.config.form.cajeros')], limit=1):
    View.create({
        'name': 'posodoo.pos.config.form.cajeros', 'model': 'pos.config', 'mode': 'extension', 'priority': 99,
        'inherit_id': env['pos.config'].get_view(view_type='form')['id'],
        'arch_base': '<data><xpath expr="//div[@id=\'title\']" position="after"><group>'
                     '<field name="x_cajero_ids" widget="many2many_tags"/></group></xpath></data>',
    })
    log('campo visible en la ficha de la caja')

# --- 3. Usuarios de las cajas
def usuario(login, name, password, grupos):
    u = Users.with_context(active_test=False).search([('login', '=', login)], limit=1)
    if not u:
        u = Users.create({'name': name, 'login': login, 'password': password,
                          G: [(4, env.ref(g).id) for g in grupos]})
        log('usuario creado: %s' % login)
    return u

ana = usuario(os.environ.get('POS_ANA_LOGIN', 'ana@posodoo.local'), 'Ana Administradora', 'ana12345', ['point_of_sale.group_pos_manager'])
carlos = usuario(os.environ.get('POS_CARLOS_LOGIN', 'carlos@posodoo.local'), 'Carlos Cajero', 'carlos12345', ['point_of_sale.group_pos_user'])
maria = usuario(os.environ.get('POS_MARIA_LOGIN', 'maria@posodoo.local'), 'María Sánchez', 'maria12345', ['point_of_sale.group_pos_user'])

# --- 4. Cajas: la que ya existe pasa a ser "Caja 1"; se crean Caja 2 y Caja 3 con los mismos métodos de pago
Config = env['pos.config']
principal = Config.search([], order='id', limit=1)
if principal.name != 'Caja 1' and not Config.search([('name', '=', 'Caja 1')], limit=1):
    principal.name = 'Caja 1'
cajas = {}
for nombre, usuario_caja in (('Caja 1', carlos), ('Caja 2', maria), ('Caja 3', ana)):
    caja = Config.search([('name', '=', nombre)], limit=1)
    if not caja:
        # Odoo exige un método de pago en EFECTIVO propio (con su diario) por caja; la tarjeta se comparte.
        diario = env['account.journal'].create({'name': 'Efectivo %s' % nombre, 'type': 'cash',
                                                'code': 'E%s' % nombre[-1], 'company_id': principal.company_id.id})
        efectivo = env['pos.payment.method'].create({'name': 'Efectivo', 'type': 'cash', 'journal_id': diario.id,
                                                     'company_id': principal.company_id.id})
        compartidos = principal.payment_method_ids.filtered(lambda m: m.type != 'cash')
        caja = Config.create({'name': nombre, 'payment_method_ids': [(6, 0, (efectivo | compartidos).ids)]})
        log('%s creada' % nombre)
    if not caja.x_cajero_ids and not Config.search([('x_cajero_ids', 'in', usuario_caja.id)], limit=1):
        caja.x_cajero_ids = [(4, usuario_caja.id)]
        log('%s asignada a %s' % (nombre, usuario_caja.name))
    cajas[nombre] = caja

# --- 5. Abrir la sesión de cada caja (a nombre de Ana, administradora)
for nombre, caja in cajas.items():
    s = env['pos.session'].search([('config_id', '=', caja.id), ('state', '!=', 'closed')], limit=1)
    if not s:
        s = env['pos.session'].create({'config_id': caja.id, 'user_id': ana.id})
    if s.state == 'opening_control':
        s.set_opening_control(0, '')
    log('%s: sesión %s (%s)' % (nombre, s.name, s.state))
env.cr.commit()
# --- 6. Permisos del usuario de integración para el panel de administración del POS
#        (crear usuarios y cambiar roles, crear productos, ajustar stock). Solo los usa la API key del backend.
integ = Users.search([('login', '=', 'integracion.pos@posodoo.local')], limit=1)
if integ:
    for xmlid in ('base.group_erp_manager', 'product.group_product_manager', 'stock.group_stock_manager',
                'account.group_account_manager'):
        grupo = env.ref(xmlid, raise_if_not_found=False)
        if grupo:
            integ.write({G: [(4, grupo.id)]})
    log('permisos de administración concedidos a Integración POS')
    env.cr.commit()
print('CAJAS_LISTAS')
