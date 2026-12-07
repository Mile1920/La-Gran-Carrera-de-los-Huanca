import { useEffect, useState } from 'react'
import { LEVELS_DATA } from '../data/gameData'

export function LevelsSection({ onModalChange }) {
  const [selectedLevel, setSelectedLevel] = useState(null)

  useEffect(() => {
    onModalChange?.(Boolean(selectedLevel))
  }, [selectedLevel, onModalChange])

  useEffect(() => {
    if (!selectedLevel) return undefined
    const onKeyDown = (e) => {
      if (e.key === 'Escape') setSelectedLevel(null)
    }
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [selectedLevel])

  return (
    <section id="niveles" className="slide-inner section--navy">
      <div className="container">
        <div className="section-header section-header--center">
          <span className="eyebrow">Diapositiva 04 · Tres grandes niveles</span>
          <h2 className="section-title">
            De la plaza festiva a la <span>cumbre del Calvario</span>
          </h2>
          <p className="section-lead">
            Cada etapa de la campaña conecta directamente las tradiciones del pueblo con desafíos mecánicos y la ascensión definitiva en bicicleta de montaña.
          </p>
        </div>

        <div className="levels-grid">
          {LEVELS_DATA.map((level) => (
            <article key={level.id} className="level-card">
              <div className="level-card__media">
                <img src={level.image} alt={level.title} />
                <span className="level-card__num">{level.number}</span>
                <span className="level-card__tag">{level.tag}</span>
              </div>

              <div className="level-card__body">
                <h3 className="level-card__title">{level.title}</h3>
                <p className="level-card__summary">{level.summary}</p>
                <ul className="level-card__features">
                  {level.features.map((feat) => (
                    <li key={feat}>{feat}</li>
                  ))}
                </ul>

                <div className="level-card__footer">
                  <span className="level-card__metric">{level.metric}</span>
                  <button
                    type="button"
                    className="btn btn--ghost"
                    onClick={() => setSelectedLevel(level)}
                  >
                    Ver ficha
                  </button>
                </div>
              </div>
            </article>
          ))}
        </div>
      </div>

      {selectedLevel && (
        <div
          className="modal-backdrop"
          role="dialog"
          aria-modal="true"
          aria-labelledby="level-modal-title"
          onClick={() => setSelectedLevel(null)}
        >
          <div className="modal-panel" onClick={(e) => e.stopPropagation()}>
            <button
              type="button"
              className="modal-close"
              aria-label="Cerrar ficha del nivel"
              onClick={() => setSelectedLevel(null)}
            >
              ×
            </button>

            <span className="eyebrow">{selectedLevel.number} · {selectedLevel.tag}</span>
            <h3 id="level-modal-title" className="section-title" style={{ fontSize: '1.7rem' }}>
              {selectedLevel.title}
            </h3>
            <p className="section-lead" style={{ marginBottom: '1rem' }}>
              {selectedLevel.summary}
            </p>

            <div className="showcase-thumbs" style={{ gridTemplateColumns: 'repeat(2, minmax(0, 1fr))', marginBottom: '1rem' }}>
              <div className="showcase-stage">
                <img src={selectedLevel.image} alt={selectedLevel.title} />
                <div className="showcase-stage__caption">
                  <strong>Escenario principal</strong>
                  <span>{selectedLevel.title}</span>
                </div>
              </div>
              <div className="showcase-stage">
                <img src={selectedLevel.secondaryImage} alt={selectedLevel.secondaryLabel} />
                <div className="showcase-stage__caption">
                  <strong>Zona clave</strong>
                  <span>{selectedLevel.secondaryLabel}</span>
                </div>
              </div>
            </div>

            <ul className="level-card__features">
              {selectedLevel.features.map((feat) => (
                <li key={feat}>{feat}</li>
              ))}
            </ul>
          </div>
        </div>
      )}
    </section>
  )
}
