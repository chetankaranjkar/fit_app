import { BODY_MAP_PARTS, type BodyMapPart } from '../../lib/transformationAnalytics'

const FRONT_REGIONS: { part: BodyMapPart; d: string; labelX: number; labelY: number }[] = [
  { part: 'neck', d: 'M92 46 h16 v18 h-16 z', labelX: 100, labelY: 56 },
  { part: 'shoulders', d: 'M58 68 h84 v16 h-84 z', labelX: 100, labelY: 78 },
  { part: 'chest', d: 'M72 86 h56 v28 h-56 z', labelX: 100, labelY: 102 },
  { part: 'biceps', d: 'M46 88 h18 v36 h-18 z M136 88 h18 v36 h-18 z', labelX: 100, labelY: 108 },
  { part: 'forearms', d: 'M42 126 h16 v34 h-16 z M142 126 h16 v34 h-16 z', labelX: 100, labelY: 144 },
  { part: 'waist', d: 'M76 116 h48 v22 h-48 z', labelX: 100, labelY: 128 },
  { part: 'hips', d: 'M72 138 h56 v20 h-56 z', labelX: 100, labelY: 150 },
  { part: 'thighs', d: 'M74 160 h22 v48 h-22 z M104 160 h22 v48 h-22 z', labelX: 100, labelY: 184 },
  { part: 'calves', d: 'M76 212 h18 v42 h-18 z M106 212 h18 v42 h-18 z', labelX: 100, labelY: 234 },
]

const BACK_REGIONS: { part: BodyMapPart; d: string; labelX: number; labelY: number }[] = [
  { part: 'neck', d: 'M92 46 h16 v18 h-16 z', labelX: 100, labelY: 56 },
  { part: 'shoulders', d: 'M58 68 h84 v16 h-84 z', labelX: 100, labelY: 78 },
  { part: 'biceps', d: 'M46 88 h18 v36 h-18 z M136 88 h18 v36 h-18 z', labelX: 100, labelY: 108 },
  { part: 'forearms', d: 'M42 126 h16 v34 h-16 z M142 126 h16 v34 h-16 z', labelX: 100, labelY: 144 },
  { part: 'waist', d: 'M76 116 h48 v22 h-48 z', labelX: 100, labelY: 128 },
  { part: 'hips', d: 'M72 138 h56 v20 h-56 z', labelX: 100, labelY: 150 },
  { part: 'thighs', d: 'M74 160 h22 v48 h-22 z M104 160 h22 v48 h-22 z', labelX: 100, labelY: 184 },
  { part: 'calves', d: 'M76 212 h18 v42 h-18 z M106 212 h18 v42 h-18 z', labelX: 100, labelY: 234 },
]

function Silhouette({
  view,
  selected,
  onSelect,
}: {
  view: 'front' | 'back'
  selected: BodyMapPart
  onSelect: (part: BodyMapPart) => void
}) {
  const regions = view === 'front' ? FRONT_REGIONS : BACK_REGIONS
  return (
    <svg viewBox="0 0 200 270" className="mx-auto h-72 w-full max-w-[220px]" role="img" aria-label={`${view} body measurement map`}>
      <ellipse cx="100" cy="28" rx="16" ry="18" className="fill-white/10 stroke-white/30" />
      <path
        d="M78 48 C70 52 62 64 58 78 L46 150 C44 160 50 166 58 162 L66 120 L70 168 L68 250 C68 258 78 260 82 252 L90 176 L100 176 L110 176 L118 252 C122 260 132 258 132 250 L130 168 L134 120 L142 162 C150 166 156 160 154 150 L142 78 C138 64 130 52 122 48 Z"
        className="fill-white/[0.06] stroke-white/25"
      />
      {regions.map((region) => {
        const active = selected === region.part
        return (
          <path
            key={`${view}-${region.part}`}
            d={region.d}
            tabIndex={0}
            role="button"
            aria-pressed={active}
            aria-label={`Select ${region.part}`}
            className={`cursor-pointer outline-none ${active ? 'fill-orange-400/50 stroke-orange-200' : 'fill-white/10 stroke-white/20 hover:fill-white/20'}`}
            onClick={() => onSelect(region.part)}
            onKeyDown={(event) => {
              if (event.key === 'Enter' || event.key === ' ') {
                event.preventDefault()
                onSelect(region.part)
              }
            }}
          />
        )
      })}
    </svg>
  )
}

export function BodySilhouetteMap({
  selected,
  onSelect,
}: {
  selected: BodyMapPart
  onSelect: (part: BodyMapPart) => void
}) {
  return (
    <div className="grid gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
      <div className="grid gap-3 sm:grid-cols-2">
        <div>
          <p className="mb-2 text-center text-xs font-semibold uppercase tracking-wide text-slate-400">Front</p>
          <Silhouette view="front" selected={selected} onSelect={onSelect} />
        </div>
        <div>
          <p className="mb-2 text-center text-xs font-semibold uppercase tracking-wide text-slate-400">Back</p>
          <Silhouette view="back" selected={selected} onSelect={onSelect} />
        </div>
      </div>
      <fieldset>
        <legend className="mb-2 text-sm font-semibold text-white">Body part</legend>
        <p className="mb-3 text-xs text-slate-400">
          Use these controls if you prefer not to select a region on the figure.
        </p>
        <div className="grid grid-cols-2 gap-2 sm:grid-cols-3" role="radiogroup" aria-label="Body measurement regions">
          {BODY_MAP_PARTS.map((part) => {
            const active = selected === part.id
            return (
              <button
                key={part.id}
                type="button"
                role="radio"
                aria-checked={active}
                onClick={() => onSelect(part.id)}
                className={`min-h-11 rounded-xl border px-3 py-2 text-sm font-medium ${
                  active
                    ? 'border-orange-300/60 bg-orange-400/15 text-white'
                    : 'border-white/10 bg-white/5 text-slate-200 hover:border-white/25'
                }`}
              >
                {part.label}
              </button>
            )
          })}
        </div>
      </fieldset>
    </div>
  )
}
