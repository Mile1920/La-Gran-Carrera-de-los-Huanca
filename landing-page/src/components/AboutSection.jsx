import { useState } from 'react'
import { ABOUT_DATA } from '../data/gameData'

export function AboutSection({ onViewCharacters }) {
  const [activeIndex, setActiveIndex] = useState(0)
  const current = ABOUT_DATA.showcases[activeIndex]

  return (
    <section id="sobre-el-juego" className="slide-inner section--navy">
      <div className="container">
        <div className="about-grid">
          <div>
            <span className="eyebrow">Diapositiva 02 · Sobre el juego</span>
            <h2 className="section-title">
              Tradición viva y <span>velocidad en los Andes</span>
            </h2>
            <p className="about-copy">{ABOUT_DATA.description}</p>

            <div className="pillar-grid">
              {ABOUT_DATA.pillars.map((pillar) => (
                <article key={pillar.title} className="pillar-card">
                  <h3 className="pillar-card__title">{pillar.title}</h3>
                  <p className="pillar-card__desc">{pillar.desc}</p>
                </article>
              ))}
            </div>

            <button type="button" className="btn btn--secondary" onClick={onViewCharacters}>
              Conocer personajes uno por uno
            </button>
          </div>

          <div className="about-showcase">
            <div className="showcase-stage">
              <img src={current.image} alt={current.title} />
              <div className="showcase-stage__caption">
                <strong>{current.title}</strong>
                <span>{current.caption}</span>
              </div>
            </div>

            <div className="showcase-thumbs" role="tablist" aria-label="Capturas destacadas de Pucarani">
              {ABOUT_DATA.showcases.map((item, idx) => (
                <button
                  key={item.id}
                  type="button"
                  role="tab"
                  aria-selected={idx === activeIndex}
                  aria-label={item.title}
                  className={`showcase-thumb ${idx === activeIndex ? 'showcase-thumb--active' : ''}`}
                  onClick={() => setActiveIndex(idx)}
                >
                  <img src={item.image} alt="" />
                </button>
              ))}
            </div>
          </div>
        </div>
      </div>
    </section>
  )
}
