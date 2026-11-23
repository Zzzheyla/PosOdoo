# Carga masiva para las pruebas de rendimiento: hasta N registros por tabla DENTRO de Odoo.
#   productos (product.template + product.product), clientes (res.partner),
#   ventas (pos.order) con su línea (pos.order.line) y su pago (pos.payment).
#
# Se ejecuta con el shell de Odoo (lo llama scripts/carga-masiva.ps1):
#   odoo shell -d pos_odoo < /tmp/carga_masiva.py
#
# Cómo funciona: toma como modelo un registro real que creó Odoo (un producto, un cliente y una venta
# registrada por la API) y lo copia en bloques con INSERT ... SELECT ... generate_series. Así cada fila
# tiene todas las columnas que Odoo 20 exige, sin repetir 1 millón de veces el ORM (tardaría horas).
# Es idempotente: si se vuelve a ejecutar, solo agrega lo que falta para llegar a N.
# Los registros generados se reconocen por el prefijo CM (código CM-0000001, cliente PCM0000001, venta CM/0000001).
import os
import time

N = int(os.environ.get('POS_CARGA_N', '1000000'))
LOTE = 100_000
cr = env.cr
inicio = time.time()


def log(msg):
    print('[carga_masiva] %s (%.0f s)' % (msg, time.time() - inicio), flush=True)


def columnas(tabla):
    cr.execute("""SELECT column_name FROM information_schema.columns
                  WHERE table_schema = 'public' AND table_name = %s AND column_name <> 'id'
                  ORDER BY ordinal_position""", [tabla])
    return [r[0] for r in cr.fetchall()]


def copiar(tabla, origen_id, cambios, desde, hasta, extra_from='', extra_where=''):
    """Inserta (hasta - desde + 1) copias de la fila origen_id de `tabla`, con las columnas de `cambios` reemplazadas.
    En las expresiones de `cambios`, g.n es el número de la copia y src la fila modelo."""
    cols = columnas(tabla)
    lista = ', '.join('"%s"' % c for c in cols)
    valores = ', '.join(cambios.get(c, 'src."%s"' % c) for c in cols)
    cr.execute('INSERT INTO "%s" (%s) SELECT %s FROM "%s" src CROSS JOIN generate_series(%%s, %%s) AS g(n) %s '
               'WHERE src.id = %%s %s' % (tabla, lista, valores, tabla, extra_from, extra_where),
               [desde, hasta, origen_id])
    return cr.rowcount


def contar(sql, params=None):
    cr.execute(sql, params or [])
    return cr.fetchone()[0]


def por_lotes(nombre, existentes, insertar):
    if existentes >= N:
        log('%s: ya hay %s, nada que agregar' % (nombre, existentes))
        return
    for desde in range(existentes + 1, N + 1, LOTE):
        hasta = min(desde + LOTE - 1, N)
        insertar(desde, hasta)
        cr.commit()
        log('%s: %s de %s' % (nombre, hasta, N))


AHORA = "(now() at time zone 'UTC')"
CODIGO = "'CM-' || lpad(g.n::text, 7, '0')"

# ------------------------------------------------------------------ productos
modelo_prod = env['product.product'].search([('default_code', '=', 'PROD-001')], limit=1)
if not modelo_prod:
    raise Exception('No existe el producto PROD-001. Ejecute primero scripts/instalar-desde-cero.ps1.')
modelo_tmpl = modelo_prod.product_tmpl_id
impuestos = modelo_tmpl.taxes_id.ids


# Nombres variados como en un catálogo real (artículo + marca + color + número), para que una palabra
# común no coincida con todo el millón: cada artículo ~4 %, cada marca 5 %, cada color 10 %.
# Cada artículo con su categoría del POS (las crea configurar_pos.py).
ARTICULOS = [('Cuaderno', 'Cuadernos'), ('Bolígrafo', 'Escritura'), ('Lápiz', 'Escritura'), ('Borrador', 'Arte'),
             ('Resma', 'Papel'), ('Carpeta', 'Oficina'), ('Marcador', 'Escritura'), ('Regla', 'Oficina'),
             ('Tijera', 'Oficina'), ('Goma', 'Arte'), ('Cinta', 'Oficina'), ('Grapadora', 'Oficina'),
             ('Calculadora', 'Oficina'), ('Agenda', 'Cuadernos'), ('Libreta', 'Cuadernos'), ('Sobre', 'Papel'),
             ('Etiqueta', 'Papel'), ('Corrector', 'Escritura'), ('Compás', 'Arte'), ('Pincel', 'Arte'),
             ('Témpera', 'Arte'), ('Cartulina', 'Papel'), ('Archivador', 'Oficina'), ('Clip', 'Oficina'),
             ('Mochila', 'Cuadernos')]
MARCAS = ['Norma', 'Pelikan', 'Faber', 'Bic', 'Pilot', 'Stabilo', 'Maped', 'Staedtler', 'Artesco', 'Paper Mate',
          'Kores', 'Casio', 'Scribe', 'Estrella', 'Andina', 'Pacífico', 'Austral', 'Chimborazo', 'Galápagos', 'Tungurahua']
COLORES = ['Rojo', 'Azul', 'Verde', 'Negro', 'Blanco', 'Amarillo', 'Morado', 'Naranja', 'Gris', 'Celeste']


def arreglo(valores):
    return 'ARRAY[%s]' % ','.join("'%s'" % v for v in valores)


ids_categoria = {c.name: c.id for c in env['pos.category'].search([])}
categoria_por_articulo = [ids_categoria.get(cat) for _, cat in ARTICULOS]
cat_array = 'ARRAY[%s]::int[]' % ','.join(str(c or 0) for c in categoria_por_articulo)


def insertar_productos(desde, hasta):
    nombre = ("(%s)[1 + mod(g.n, %d)] || ' ' || (%s)[1 + mod(g.n / %d, %d)] || ' ' || (%s)[1 + mod(g.n / %d, %d)]"
              " || ' ' || lpad(g.n::text, 7, '0')") % (
        arreglo([a for a, _ in ARTICULOS]), len(ARTICULOS), arreglo(MARCAS), len(ARTICULOS), len(MARCAS),
        arreglo(COLORES), len(ARTICULOS) * len(MARCAS), len(COLORES))
    copiar('product_template', modelo_tmpl.id, {
        'name': "jsonb_build_object('en_US', %s, 'es_EC', %s)" % (nombre, nombre),
        'default_code': CODIGO,
        'barcode': 'NULL',
        'list_price': 'round((0.25 + mod(g.n, 400) * 0.25)::numeric, 2)',
        'available_in_pos': 'true', 'sale_ok': 'true', 'active': 'true',
        'create_date': AHORA, 'write_date': AHORA,
    }, desde, hasta)
    filtro_tmpl = "AND t.default_code BETWEEN 'CM-%07d' AND 'CM-%07d'" % (desde, hasta)
    # Una variante por plantilla (lo que Odoo crea para un producto sin atributos).
    copiar('product_product', modelo_prod.id, {
        'product_tmpl_id': 't.id',
        'default_code': 't.default_code',
        'barcode': "'779' || substr(t.default_code, 4)",
        'lst_price': 't.list_price',
        'create_date': AHORA, 'write_date': AHORA,
    }, 1, 1, extra_from='JOIN product_template t ON true',
       extra_where=filtro_tmpl + ' AND NOT EXISTS (SELECT 1 FROM product_product p WHERE p.product_tmpl_id = t.id)')
    if impuestos:
        cr.execute('INSERT INTO product_taxes_rel (prod_id, tax_id) SELECT t.id, x FROM product_template t, '
                   'unnest(%%s::int[]) x WHERE true %s ON CONFLICT DO NOTHING' % filtro_tmpl, [impuestos])
    if all(categoria_por_articulo):
        cr.execute('INSERT INTO pos_category_product_template_rel (product_template_id, pos_category_id) '
                   'SELECT t.id, (%s)[1 + mod(substr(t.default_code, 4)::int, %s)] FROM product_template t WHERE true %s '
                   'ON CONFLICT DO NOTHING' % (cat_array, len(ARTICULOS), filtro_tmpl))


por_lotes('Productos', contar("SELECT count(*) FROM product_template WHERE default_code LIKE 'CM-%%'"), insertar_productos)

# ------------------------------------------------------------------ clientes
modelo_cli = env['res.partner'].search([('vat', '=', '1710034065')], limit=1)
if not modelo_cli:
    raise Exception('No existe el cliente de prueba 1710034065. Ejecute primero scripts/instalar-desde-cero.ps1.')


def insertar_clientes(desde, hasta):
    nombre = "'Cliente ' || lpad(g.n::text, 7, '0')"
    copiar('res_partner', modelo_cli.id, {
        'name': nombre, 'complete_name': nombre,
        'vat': "'PCM' || lpad(g.n::text, 7, '0')",
        'email': "'cliente' || g.n || '@carga.local'", 'email_normalized': "'cliente' || g.n || '@carga.local'",
        'commercial_partner_id': 'NULL', 'parent_id': 'NULL', 'user_id': 'NULL',
        'create_date': AHORA, 'write_date': AHORA,
    }, desde, hasta)
    # En Odoo un cliente sin empresa es su propio "commercial partner".
    cr.execute("UPDATE res_partner SET commercial_partner_id = id WHERE commercial_partner_id IS NULL "
               "AND vat BETWEEN %s AND %s", ['PCM%07d' % desde, 'PCM%07d' % hasta])


por_lotes('Clientes', contar("SELECT count(*) FROM res_partner WHERE vat LIKE 'PCM%%'"), insertar_clientes)

# ------------------------------------------------------------------ ventas
config_id = int(os.environ.get('POS_CONFIG_ID', '0')) or env['pos.config'].search([], order='id', limit=1).id
modelo_venta = env['pos.order'].search([('config_id', '=', config_id), ('state', 'in', ['paid', 'done']),
                                        ('lines', '!=', False), ('payment_ids', '!=', False),
                                        ('name', 'not like', 'CM/')], order='id desc', limit=1)
if not modelo_venta:
    raise Exception('No hay ninguna venta registrada en la caja %s. Haga una venta desde el POS '
                    '(o ejecute scripts/probar-api-dotnet.ps1) y vuelva a ejecutar.' % config_id)
modelo_linea = modelo_venta.lines[0]
modelo_pago = modelo_venta.payment_ids.filtered(lambda p: not p.is_change)[:1] or modelo_venta.payment_ids[:1]
# Cajeros reales del POS (sin el usuario de integración, que solo usa la API key).
cajeros = env['res.users'].search([('share', '=', False), ('active', '=', True),
                                   ('login', '!=', 'integracion.pos@posodoo.local')]).filtered(
    lambda u: u.has_group('point_of_sale.group_pos_user')).ids or [modelo_venta.user_id.id]
cajeros_array = 'ARRAY[%s]::int[]' % ','.join(str(c) for c in cajeros)
cr.execute("SELECT min(id), max(id) FROM res_partner WHERE vat LIKE 'PCM%%'", [])
cli_min, cli_max = cr.fetchone()
estados = "(ARRAY['paid','paid','paid','done','invoiced','cancel'])[1 + mod(g.n, 6)]"


def insertar_ventas(desde, hasta):
    copiar('pos_order', modelo_venta.id, {
        'name': "'CM/' || lpad(g.n::text, 7, '0')",
        'pos_reference': "'CM-' || lpad(g.n::text, 7, '0')",
        'tracking_number': "lpad(mod(g.n, 1000)::text, 3, '0')",
        'ticket_code': "substr(md5(g.n::text), 1, 5)",
        'uuid': 'gen_random_uuid()::text',
        'access_token': 'gen_random_uuid()::text',
        'account_move': 'NULL',
        'state': estados,
        'sequence_number': 'g.n',
        'user_id': '(%s)[1 + mod(g.n, %s)]' % (cajeros_array, len(cajeros)),
        # Dos de cada tres ventas a un cliente generado; el resto a Consumidor final (el del modelo).
        'partner_id': ('CASE WHEN mod(g.n, 3) = 0 THEN src.partner_id ELSE %s + mod(g.n, %s) END'
                       % (cli_min, cli_max - cli_min + 1)) if cli_min else 'src.partner_id',
        # Repartidas en el último año, de la más reciente a la más antigua.
        'date_order': AHORA + " - make_interval(secs => g.n * 31)",
        'create_date': AHORA, 'write_date': AHORA,
    }, desde, hasta)
    rango = "AND o.name BETWEEN 'CM/%07d' AND 'CM/%07d'" % (desde, hasta)
    copiar('pos_order_line', modelo_linea.id, {
        'order_id': 'o.id', 'uuid': 'gen_random_uuid()::text', 'refunded_orderline_id': 'NULL',
        'create_date': AHORA, 'write_date': AHORA,
    }, 1, 1, extra_from='JOIN pos_order o ON true', extra_where=rango)
    if modelo_pago:
        copiar('pos_payment', modelo_pago.id, {
            'pos_order_id': 'o.id', 'uuid': 'gen_random_uuid()::text', 'account_move_id': 'NULL',
            'payment_date': 'o.date_order', 'create_date': AHORA, 'write_date': AHORA,
        }, 1, 1, extra_from='JOIN pos_order o ON true', extra_where=rango)


por_lotes('Ventas', contar("SELECT count(*) FROM pos_order WHERE name LIKE 'CM/%%'"), insertar_ventas)

# ------------------------------------------------------------------ índices para responder en < 1 s
# Odoo ya trae índices en date_order, config_id, user_id, vat y un índice trigram en el nombre del producto.
# Estos cubren exactamente las consultas que hace la API .NET (filtros + orden + paginación).
indices = [
    "CREATE EXTENSION IF NOT EXISTS pg_trgm",
    "CREATE INDEX IF NOT EXISTS posodoo_product_code_trgm ON product_product USING gin (default_code gin_trgm_ops)",
    "CREATE INDEX IF NOT EXISTS posodoo_order_config_date ON pos_order (config_id, date_order DESC, id DESC)",
    "CREATE INDEX IF NOT EXISTS posodoo_order_config_user_date ON pos_order (config_id, user_id, date_order DESC, id DESC)",
    "CREATE INDEX IF NOT EXISTS posodoo_order_config_state_date ON pos_order (config_id, state, date_order DESC, id DESC)",
    "CREATE INDEX IF NOT EXISTS posodoo_order_name_trgm ON pos_order USING gin (name gin_trgm_ops)",
    "CREATE INDEX IF NOT EXISTS posodoo_partner_name_trgm ON res_partner USING gin (name gin_trgm_ops)",
    "CREATE INDEX IF NOT EXISTS posodoo_partner_vat_trgm ON res_partner USING gin (vat gin_trgm_ops)",
    "CREATE INDEX IF NOT EXISTS posodoo_pos_categ_rel ON pos_category_product_template_rel (pos_category_id, product_template_id)",
    "ANALYZE product_template", "ANALYZE product_product", "ANALYZE res_partner",
    "ANALYZE pos_order", "ANALYZE pos_order_line", "ANALYZE pos_payment", "ANALYZE pos_category_product_template_rel",
]
for sql in indices:
    cr.execute(sql)
cr.commit()
log('Indices y estadisticas listos')

# Carga en memoria las tablas e índices de las búsquedas más usadas. Con shared_preload_libraries=pg_prewarm
# (docker-compose.yml), PostgreSQL recuerda esta lista y la vuelve a cargar cada vez que se enciende.
cr.execute("CREATE EXTENSION IF NOT EXISTS pg_prewarm")
cr.execute("""SELECT count(pg_prewarm(c.oid)) FROM pg_class c
               WHERE c.relname IN ('product_template', 'product_product', 'pos_category_product_template_rel')
                  OR c.relname LIKE 'posodoo_%%'
                  OR c.oid IN (SELECT i.indexrelid FROM pg_index i JOIN pg_class t ON t.oid = i.indrelid
                               WHERE t.relname IN ('product_template', 'product_product'))""", [])
precargadas = cr.fetchone()[0]
cr.commit()
log('Tablas e indices cargados en memoria: %s' % precargadas)

for tabla, filtro in [('product_product', "default_code LIKE 'CM-%%'"), ('res_partner', "vat LIKE 'PCM%%'"),
                      ('pos_order', "name LIKE 'CM/%%'"), ('pos_order_line', 'true'), ('pos_payment', 'true')]:
    log('%s: %s registros' % (tabla, contar('SELECT count(*) FROM %s WHERE %s' % (tabla, filtro))))
log('LISTO')
