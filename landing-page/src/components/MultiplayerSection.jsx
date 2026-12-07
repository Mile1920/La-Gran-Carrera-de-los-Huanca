import { useState } from 'react'
import { MULTIPLAYER_DATA } from '../data/gameData'

export function MultiplayerSection() {
  const [viewIndex, setViewIndex] = useState(0)
  const activeView = MULTIPLAYER_DATA.views[viewIndex]

  return (
    <section id="multijugador" className="slide-inner section--navy">
      <div className="container">
        <div className="multiplayer-grid">
          <div className="split-viewer">
            <div className="split-viewer__tabs" role="tablist" aria-label="Capturas en pantalla dividida">
              {MULTIPLAYER_DATA.views.map((view, idx) => (
                <button
                  key={view.id}
                  type="button"
                  role="tab"
                  aria-selected={idx === viewIndex}
                  className={`split-tab ${idx === viewIndex ? 'split-tab--active' : ''}`}
                  onClick={() => setViewIndex(idx)}
                >
                  {view.label}
                </button>
              ))}
            </div>

            <div className="split-viewer__frame">
              <img src={activeView.image} alt={activeView.label} />
              <div className="split-viewer__divider" aria-hidden="true" />
            </div>

            <div className="split-viewer__labels">
              <span>{activeView.leftCaption}</span>
              <span>{activeView.rightCaption}</span>
            </div>
          </div>

          <div>
            <span className="eyebrow">Diapositiva 06 · Juega con un amigo</span>
            <h2 className="section-title">
              Pantalla dividida para <span>dos jugadores locales</span>
            </h2>
            <p className="section-lead" style={{ marginBottom: '1.15rem' }}>
              Comparte la misma computadora para cooperar en el pueblo, competir en los puestos de la fiesta y disputar cada curva rumbo al Santuario del Calvario.
            </p>

            <div className="mp-highlights">
              {MULTIPLAYER_DATA.highlights.map((item) => (
                <article key={item.title} className="mp-card">
                  <h3>{item.title}</h3>
                  <p>{item.desc}</p>
                </article>
              ))}
            </div>

            <div className="controls-dual">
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
          </div>
        </div>
      </div>
    </section>
  )
}
