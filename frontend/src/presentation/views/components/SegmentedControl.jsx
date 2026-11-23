/**
 * Filtro segmentado: un grupo de opciones excluyentes que filtran al instante, sin botón "Buscar".
 * @param {{ name:string, label:string, options:{value:any, label:string}[], value:any, onChange:(v:any)=>void,
 *           disabled?:boolean }} props
 */
export default function SegmentedControl({ name, label, options, value, onChange, disabled }) {
  return (
    <div className="segmented" role="radiogroup" aria-label={label}>
      {options.map((o) => {
        const id = `${name}-${o.value ?? 'todos'}`
        return (
          <span key={id}>
            <input type="radio" className="btn-check" name={name} id={id} autoComplete="off" disabled={disabled}
              checked={value === o.value} onChange={() => onChange(o.value)} />
            <label className="btn btn-sm btn-outline-primary" htmlFor={id}>{o.label}</label>
          </span>
        )
      })}
    </div>
  )
}
