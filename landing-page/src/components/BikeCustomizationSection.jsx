import { useState } from 'react'
import { BIKE_UPGRADES } from '../data/gameData'
import { PartIcon } from './Icons'

export function BikeCustomizationSection() {
  const [selectedId, setSelectedId] = useState(BIKE_UPGRADES[0].id)
  const [compareFullBuild, setCompareFullBuild] = useState(true)

  const activePart =
    BIKE_UPGRADES.find((part) => part.id === selectedId) ?? BIKE_UPGRADES[0]

  const baseStats = {
    speed: 62,
    accel: 60,
    handling: 58,
    wind: 54,
  }

  const computeValue = (key) => {
    if (compareFullBuild) {
      return Math.min(100, baseStats[key] + Math.round(activePart.statsDelta[key] * 1.1) + 14)
    }
    return Math.min(100, baseStats[key] + activePart.statsDelta[key])
  }

  const statRows = [
    { key: 'speed', label: 'Velocidad máxima (56 → 67.2 km/h)' },
    { key: 'accel', label: 'Aceleración y empuje en subida' },
    { key: 'handling', label: 'Control en curvas y frenado' },
    { key: 'wind', label: 'Estabilidad frente al viento del Calvario' },
  ]

  return (
    <section id="bicicletas" className="slide-inner section--forest">
      <div className="container">
        <div className="section-header" style={{ marginBottom: '1.35rem' }}>
          <span className="eyebrow">Diapositiva 05 · Personaliza tu bicicleta</span>
          <h2 className="section-title">
            Ingeniería andina en el <span>Taller de Don Braulio</span>
          </h2>
          <p className="section-lead">
            Cada componente mejorado impacta directamente en la física de ascenso, resistencia al viento y velocidad punta de la Chachapuma Andina y el Cóndor del Altiplano.
          </p>
        </div>

        <div className="bike-lab">
          <div className="bike-visual-panel">
            <div className="bike-visual-frame">
              <img
                src="/images/bicicletas-mtb.webp"
                alt="Bicicletas MTB Chachapuma Andina y Cóndor del Altiplano en Unity 6"
              />
              <span className="bike-visual-badge">
                Pieza enfocada: {activePart.name}
              </span>
            </div>

            <div className="bike-stats">
              <div className="bike-stats__top">
                <h3>Rendimiento en ruta · {activePart.bonus}</h3>
                <div className="bike-mode-toggle" role="group" aria-label="Modo de comparación mecánica">
                  <button
                    type="button"
                    className={`bike-mode-btn ${!compareFullBuild ? 'bike-mode-btn--active' : ''}`}
                    onClick={() => setCompareFullBuild(false)}
                  >
                    Solo esta pieza
                  </button>
                  <button
                    type="button"
                    className={`bike-mode-btn ${compareFullBuild ? 'bike-mode-btn--active' : ''}`}
                    onClick={() => setCompareFullBuild(true)}
                  >
                    Taller completo
                  </button>
                </div>
              </div>

              {statRows.map((row) => {
                const value = computeValue(row.key)
                return (
                  <div key={row.key}>
                    <div className="stat-row__meta">
                      <span>{row.label}</span>
                      <strong>{value}%</strong>
                    </div>
                    <div className="stat-bar" aria-hidden="true">
                      <div className="stat-bar__fill" style={{ width: `${value}%` }} />
                    </div>
                  </div>
                )
              })}
            </div>
          </div>

          <div className="parts-grid" role="list" aria-label="Componentes mejorables de la bicicleta">
            {BIKE_UPGRADES.map((part) => {
              const isSelected = part.id === activePart.id
              return (
                <button
                  key={part.id}
                  type="button"
                  aria-pressed={isSelected}
                  className={`part-card ${isSelected ? 'part-card--active' : ''}`}
                  onClick={() => setSelectedId(part.id)}
                >
                  <span className="part-card__icon">
                    <PartIcon partId={part.id} />
                  </span>
                  <div>
                    <div className="part-card__head">
                      <h3>{part.name}</h3>
                      <span className="part-card__bonus">{part.bonus}</span>
                    </div>
                    <p className="part-card__desc">{part.summary}</p>
                  </div>
                </button>
              )
            })}
          </div>
        </div>
      </div>
    </section>
  )
}
