import { useState } from 'react'
import { CHARACTERS_DATA } from '../data/gameData'
import { ChevronIcon } from './Icons'

export function CharactersSection() {
  const [charIndex, setCharIndex] = useState(0)
  const activeChar = CHARACTERS_DATA[charIndex]

  const prevChar = () => {
    setCharIndex((prev) => (prev - 1 + CHARACTERS_DATA.length) % CHARACTERS_DATA.length)
  }

  const nextChar = () => {
    setCharIndex((prev) => (prev + 1) % CHARACTERS_DATA.length)
  }

  return (
    <section id="personajes" className="slide-inner section--earth">
      <div className="container">
        <div className="section-header" style={{ marginBottom: '1.25rem' }}>
          <span className="eyebrow">Diapositiva 03 · Personajes uno por uno</span>
          <h2 className="section-title">
            Protagonistas y habitantes <span>de Pucarani</span>
          </h2>
        </div>

        <article className="char-spotlight" aria-live="polite">
          <div className="char-portrait-wrap">
            <img
              key={activeChar.id}
              src={activeChar.image}
              alt={`${activeChar.name} — ${activeChar.role}`}
            />
            <span className="char-portrait-index">
              {String(charIndex + 1).padStart(2, '0')} / {String(CHARACTERS_DATA.length).padStart(2, '0')}
            </span>
          </div>

          <div>
            <span className="eyebrow">{activeChar.role}</span>
            <h3 className="char-info__name">{activeChar.name}</h3>

            <div className="char-info__meta">
              <span className="char-badge">{activeChar.badge}</span>
              <span className="char-badge">{activeChar.accent}</span>
            </div>

            <p className="char-info__summary">{activeChar.summary}</p>

            <ul className="level-card__features">
              {activeChar.details.map((detail) => (
                <li key={detail}>{detail}</li>
              ))}
            </ul>

            <div className="char-carousel-bar">
              <div className="modal-nav-btns">
                <button
                  type="button"
                  className="btn btn--ghost"
                  onClick={prevChar}
                  aria-label="Personaje anterior"
                >
                  <ChevronIcon direction="left" size={16} />
                  Anterior
                </button>
                <button
                  type="button"
                  className="btn btn--primary"
                  onClick={nextChar}
                  aria-label="Siguiente personaje"
                  style={{ padding: '0.6rem 1.15rem', fontSize: '0.8rem' }}
                >
                  Siguiente personaje
                  <ChevronIcon direction="right" size={16} />
                </button>
              </div>
            </div>

            <div className="char-selector-pills" role="tablist" aria-label="Seleccionar personaje individual">
              {CHARACTERS_DATA.map((char, idx) => (
                <button
                  key={char.id}
                  type="button"
                  role="tab"
                  aria-selected={idx === charIndex}
                  className={`char-pill-btn ${idx === charIndex ? 'char-pill-btn--active' : ''}`}
                  onClick={() => setCharIndex(idx)}
                >
                  {char.name}
                </button>
              ))}
            </div>
          </div>
        </article>
      </div>
    </section>
  )
}
