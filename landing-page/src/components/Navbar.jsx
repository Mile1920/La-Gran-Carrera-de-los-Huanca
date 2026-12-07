import { useState } from 'react'
import { SLIDES } from '../data/gameData'
import { MenuIcon } from './Icons'

export function Navbar({ activeSlide, onSelectSlide, onWatchTrailer }) {
  const [drawerOpen, setDrawerOpen] = useState(false)

  const handleJump = (index) => {
    setDrawerOpen(false)
    onSelectSlide(index)
  }

  return (
    <header className="navbar">
      <div className="container navbar__inner">
        <button
          type="button"
          className="brand"
          aria-label="Inicio — La Bicicleta de los Huancas"
          onClick={() => handleJump(0)}
        >
          <img src="/favicon.svg" alt="" className="brand__logo" />
          <span className="brand__text">
            <span className="brand__title">Los Huancas</span>
            <span className="brand__sub">La Gran Carrera</span>
          </span>
        </button>

        <nav aria-label="Navegación principal por diapositivas">
          <ul className="nav-links">
            {SLIDES.slice(0, 8).map((slide, idx) => (
              <li key={slide.id}>
                <button
                  type="button"
                  className={`nav-link-btn ${idx === activeSlide ? 'nav-link-btn--active' : ''}`}
                  onClick={() => handleJump(idx)}
                >
                  {slide.navLabel}
                </button>
              </li>
            ))}
          </ul>
        </nav>

        <div className="navbar__actions">
          <button
            type="button"
            className="btn btn--primary nav-cta"
            onClick={onWatchTrailer}
          >
            Ver tráiler
          </button>

          <button
            type="button"
            className="nav-toggle"
            aria-expanded={drawerOpen}
            aria-controls="mobile-nav-drawer"
            aria-label={drawerOpen ? 'Cerrar menú' : 'Abrir menú'}
            onClick={() => setDrawerOpen((prev) => !prev)}
          >
            <MenuIcon open={drawerOpen} />
          </button>
        </div>
      </div>

      <div
        id="mobile-nav-drawer"
        className={`mobile-drawer ${drawerOpen ? 'mobile-drawer--open' : ''}`}
      >
        <ul className="mobile-drawer__list">
          {SLIDES.map((slide, idx) => (
            <li key={slide.id}>
              <button
                type="button"
                className={`mobile-drawer__btn ${idx === activeSlide ? 'mobile-drawer__btn--active' : ''}`}
                onClick={() => handleJump(idx)}
              >
                {String(idx + 1).padStart(2, '0')} · {slide.navLabel}
              </button>
            </li>
          ))}
        </ul>
      </div>
    </header>
  )
}
