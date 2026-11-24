# Odoo (Ecuador) llama "RUC" al campo de identificación fiscal del cliente. Aquí guarda también cédulas y pasaportes,
# así que en la lista y en la ficha del cliente se muestra como "Identificación". Es solo la etiqueta; no cambia datos. Idempotente.
V = env['ir.ui.view']
for base_xmlid, name in [('base.view_partner_tree', 'posodoo.partner.tree.identificacion'),
                         ('base.view_partner_form', 'posodoo.partner.form.identificacion')]:
    base = env.ref(base_xmlid, raise_if_not_found=False)
    if not base:
        print('  sin vista', base_xmlid); continue
    if V.search([('name', '=', name)], limit=1):
        print('  ya existe', name); continue
    V.create({'name': name, 'model': 'res.partner', 'inherit_id': base.id, 'mode': 'extension', 'priority': 99,
              'arch_base': '<data><xpath expr="//field[@name=\'vat\']" position="attributes"><attribute name="string">Identificación</attribute></xpath></data>'})
    print('  creada', name)
env.cr.commit()
