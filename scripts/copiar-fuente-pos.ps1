# Copia el codigo fuente del modulo POS de Odoo 20 a .tmp/ (ignorado por Git) para estudiarlo.
$dst = Join-Path $PSScriptRoot "..\.tmp\odoo-pos"
New-Item -ItemType Directory -Force -Path $dst | Out-Null
docker cp odoo-odoo-1:/usr/lib/python3/dist-packages/odoo/addons/point_of_sale/models/pos_order.py "$dst\pos_order.py"
docker cp odoo-odoo-1:/usr/lib/python3/dist-packages/odoo/addons/point_of_sale/models/pos_session.py "$dst\pos_session.py"
docker cp odoo-odoo-1:/usr/lib/python3/dist-packages/odoo/addons/point_of_sale/models/pos_payment.py "$dst\pos_payment.py"
Write-Host "Fuentes copiadas en .tmp\odoo-pos"
