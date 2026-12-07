import { useEffect, useState } from 'react'
import { LEVELS_DATA, MULTIPLAYER_DATA } from '../data/gameData'

export function CtaSection({ onWatchTrailer, onGoToLevels, onGoToBikes, onModalChange }) {
  const [guideOpen, setGuideOpen] = useState(false)

  useEffect(() => {
    onModalChange?.(guideOpen)
  }, [guideOpen, onModalChange])

  useEffect(() => {
    if (!guideOpen) return undefined
    const onKeyDown = (e) => {
      if (e.key === 'Escape') setGuideOpen(false)
    }
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [guideOpen])

  return (
    <section id="cta" className="cta-banner">
      <img
        src="/images/nivel3-calvario-cumbre.webp"
        alt="Santuario de la Cumbre del Cerro El Calvario en Pucarani"
        className="cta-banner__bg"
      />
      <div className="cta-banner__scrim" aria-hidden="true" />

      <div className="container cta-banner__content">
        <span className="eyebrow">Diapositiva 09 · Tu turno en la largada</span>
        <h2 className="cta-banner__title">¿ESTÁS LISTO PARA LA GRAN CARRERA?</h2>
        <p className="cta-banner__copy">
          Reúne a tu compañero de ruta, calibra tu bicicleta en el taller de Don Braulio y lleva el nombre de los Huancas hasta lo más alto de Pucarani.
        </p>

        <div className="hero__cta-group" style={{ justifyContent: 'center' }}>
          <button
            type="button"
            className="btn btn--primary"
            onClick={() => setGuideOpen(true)}
          >
            DESCUBRE LA AVENTURA
          </button>
          <button
            type="button"
            className="btn btn--secondary"
            onClick={onWatchTrailer}
          >
            Ver tráiler nuevamente
          </button>
        </div>
      </div>

      {guideOpen && (
        <div
          className="modal-backdrop"
          role="dialog"
          aria-modal="true"
          aria-labelledby="adventure-guide-title"
          onClick={() => setGuideOpen(false)}
        >
          <div className="modal-panel" onClick={(e) => e.stopPropagation()}>
            <button
              type="button"
              className="modal-close"
              aria-label="Cerrar hoja de ruta"
              onClick={() => setGuideOpen(false)}
            >
              ×
            </button>

            <span className="eyebrow">Hoja de Ruta · La Bicicleta de los Huancas</span>
            <h3 id="adventure-guide-title" className="section-title" style={{ fontSize: '1.65rem' }}>
              Prepárate para recorrer <span>Pucarani de principio a fin</span>
            </h3>

            <div className="pillar-grid" style={{ marginBottom: '1.15rem' }}>
              {LEVELS_DATA.map((lvl) => (
                <article key={lvl.id} className="pillar-card">
                  <h4 className="pillar-card__title">
                    {lvl.number}: {lvl.title}
                  </h4>
                  <p className="pillar-card__desc">{lvl.metric}</p>
                </article>
              ))}
            </div>

            <div className="controls-dual" style={{ marginBottom: '1.15rem' }}>
              <article className="control-box">
                <h4>{MULTIPLAYER_DATA.controls.j1.name}</h4>
                <ul>
                  {MULTIPLAYER_DATA.controls.j1.bindings.map((b) => (
                    <li key={b.keys}>
                      <span className="keycap">{b.keys}</span> · {b.action}
                    </li>
                  ))}
                </ul>
              </article>
              <article className="control-box">
                <h4>{MULTIPLAYER_DATA.controls.j2.name}</h4>
                <ul>
                  {MULTIPLAYER_DATA.controls.j2.bindings.map((b) => (
                    <li key={b.keys}>
                      <span className="keycap">{b.keys}</span> · {b.action}
                    </li>
                  ))}
                </ul>
              </article>
            </div>

            <div className="hero__cta-group" style={{ marginTop: 0 }}>
              <button
                type="button"
                className="btn btn--primary"
                onClick={() => {
                  setGuideOpen(false)
                  onGoToLevels()
                }}
              >
                Explorar los 3 niveles
              </button>
              <button
                type="button"
                className="btn btn--secondary"
                onClick={() => {
                  setGuideOpen(false)
                  onGoToBikes()
                }}
              >
                Ver mejoras de bicicleta
              </button>
            </div>
          </div>
        </div>
      )}
    </section>
  )
}
