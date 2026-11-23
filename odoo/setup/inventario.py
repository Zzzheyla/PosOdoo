# Inventario (stock) en Odoo para el POS. Se ejecuta con "odoo shell" y se puede repetir sin problema:
# solo toca los productos que todavía no controlan inventario, así no pisa el stock de ventas ya hechas.
#   - Productos de demostración PROD-001..005: stock inicial (PROD-004 con 2 y PROD-005 agotado, para probar los avisos).
#   - Carga masiva (CM-...): 1 millón de filas en stock_quant con una sola sentencia SQL (20 a 100 unidades cada uno).
# La API lee el stock de Odoo (qty_available) y NO deja guardar una venta que pida más unidades de las que hay.
def log(m):
    print('[inventario] ' + m, flush=True)

stock_ok = env['ir.module.module'].search_count([('name', '=', 'stock'), ('state', '=', 'installed')])
if not stock_ok:
    log('El módulo stock no está instalado. Ejecute scripts\\instalar-inventario.ps1')
else:
    company = env.company
    wh = env['stock.warehouse'].search([('company_id', '=', company.id)], limit=1)
    loc = wh.lot_stock_id
    log('Almacén %s, ubicación %s (id %s)' % (wh.name, loc.complete_name, loc.id))

    demo = {'PROD-001': 500, 'PROD-002': 500, 'PROD-003': 8, 'PROD-004': 2, 'PROD-005': 0}
    for code, qty in demo.items():
        p = env['product.product'].search([('default_code', '=', code)], limit=1)
        if not p or p.product_tmpl_id.is_storable:
            continue
        p.product_tmpl_id.is_storable = True
        if qty:
            env['stock.quant'].with_context(inventory_mode=True).create(
                {'product_id': p.id, 'location_id': loc.id, 'inventory_quantity': qty}).action_apply_inventory()
        log('%s con %s unidades' % (code, qty))

    env.cr.execute("""
        INSERT INTO stock_quant (product_id, location_id, company_id, quantity, reserved_quantity, in_date,
                                 create_date, write_date, create_uid, write_uid)
        SELECT p.id, %s, %s, 20 + (p.id %% 81), 0, now() at time zone 'utc', now() at time zone 'utc',
               now() at time zone 'utc', 1, 1
        FROM product_product p JOIN product_template t ON t.id = p.product_tmpl_id
        WHERE p.default_code LIKE 'CM-%%' AND NOT t.is_storable""", (loc.id, company.id))
    con_stock = env.cr.rowcount
    env.cr.execute("""
        UPDATE product_template t SET is_storable = true
        FROM product_product p WHERE p.product_tmpl_id = t.id AND p.default_code LIKE 'CM-%%' AND NOT t.is_storable""")
    env.cr.execute('ANALYZE stock_quant')
    env.cr.execute('ANALYZE product_template')
    env.cr.commit()
    log('Productos de la carga masiva con stock: %s' % con_stock)
    log('LISTO')
