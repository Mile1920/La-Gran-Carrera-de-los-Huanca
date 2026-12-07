import { useCallback, useEffect, useRef, useState } from 'react'
import { AboutSection } from './components/AboutSection'
import { BikeCustomizationSection } from './components/BikeCustomizationSection'
import { CharactersSection } from './components/CharactersSection'
import { CtaSection } from './components/CtaSection'
import { Footer } from './components/Footer'
import { GallerySection } from './components/GallerySection'
import { HeroSection } from './components/HeroSection'
import { ChevronIcon } from './components/Icons'
import { LevelsSection } from './components/LevelsSection'
import { MultiplayerSection } from './components/MultiplayerSection'
import { Navbar } from './components/Navbar'
import { TrailerSection } from './components/TrailerSection'
import { SLIDES } from './data/gameData'

function App() {
  const [activeSlide, setActiveSlide] = useState(0)
  const [trailerSignal, setTrailerSignal] = useState(0)
  const [modalOpen, setModalOpen] = useState(false)

  const touchStartX = useRef(null)
  const slideRefs = useRef([])

  const goToSlide = useCallback((index) => {
    const wrapped = (index + SLIDES.length) % SLIDES.length
    setActiveSlide(wrapped)
    const container = slideRefs.current[wrapped]
    if (container) {
      container.scrollTop = 0
    }
  }, [])

  const nextSlide = useCallback(() => {
    goToSlide(activeSlide + 1)
  }, [activeSlide, goToSlide])

  const prevSlide = useCallback(() => {
    goToSlide(activeSlide - 1)
  }, [activeSlide, goToSlide])

  const handleWatchTrailer = useCallback(() => {
    const trailerIdx = SLIDES.findIndex((s) => s.id === 'trailer')
    goToSlide(trailerIdx >= 0 ? trailerIdx : 7)
    setTrailerSignal((n) => n + 1)
  }, [goToSlide])

  useEffect(() => {
    if (modalOpen) return undefined
    const onKeyDown = (e) => {
      const tag = e.target?.tagName?.toLowerCase()
      if (tag === 'input' || tag === 'textarea' || tag === 'select') return
      if (e.key === 'ArrowRight') {
        nextSlide()
      } else if (e.key === 'ArrowLeft') {
        prevSlide()
      }
    }
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [modalOpen, nextSlide, prevSlide])

  const handleTouchStart = (e) => {
    touchStartX.current = e.touches[0]?.clientX ?? null
  }

  const handleTouchEnd = (e) => {
    if (touchStartX.current === null || modalOpen) return
    const endX = e.changedTouches[0]?.clientX
    if (typeof endX !== 'number') return
    const diff = touchStartX.current - endX
    touchStartX.current = null
    if (Math.abs(diff) > 65) {
      if (diff > 0) nextSlide()
      else prevSlide()
    }
  }

  const progressPct = ((activeSlide + 1) / SLIDES.length) * 100

  return (
    <div className="carousel-shell">
      <Navbar
        activeSlide={activeSlide}
        onSelectSlide={goToSlide}
        onWatchTrailer={handleWatchTrailer}
      />

      <main
        className="carousel-viewport"
        aria-roledescription="carrusel"
        aria-label="Presentación principal de La Bicicleta de los Huancas"
        onTouchStart={handleTouchStart}
        onTouchEnd={handleTouchEnd}
      >
        <div
          className="carousel-track"
          style={{ transform: `translate3d(-${activeSlide * 100}%, 0, 0)` }}
        >
          <div className="carousel-slide" ref={(el) => { slideRefs.current[0] = el }}>
            <HeroSection
              onDiscoverGame={() => goToSlide(1)}
              onWatchTrailer={handleWatchTrailer}
              onOpenGallery={() => goToSlide(6)}
            />
          </div>

          <div className="carousel-slide" ref={(el) => { slideRefs.current[1] = el }}>
            <AboutSection onViewCharacters={() => goToSlide(2)} />
          </div>

          <div className="carousel-slide" ref={(el) => { slideRefs.current[2] = el }}>
            <CharactersSection />
          </div>

          <div className="carousel-slide" ref={(el) => { slideRefs.current[3] = el }}>
            <LevelsSection onModalChange={setModalOpen} />
          </div>

          <div className="carousel-slide" ref={(el) => { slideRefs.current[4] = el }}>
            <BikeCustomizationSection />
          </div>

          <div className="carousel-slide" ref={(el) => { slideRefs.current[5] = el }}>
            <MultiplayerSection />
          </div>

          <div className="carousel-slide" ref={(el) => { slideRefs.current[6] = el }}>
            <GallerySection
              onWatchTrailer={handleWatchTrailer}
              onModalChange={setModalOpen}
            />
          </div>

          <div className="carousel-slide" ref={(el) => { slideRefs.current[7] = el }}>
            <TrailerSection
              isActiveSlide={activeSlide === 7}
              playSignal={trailerSignal}
            />
          </div>

          <div
            className="carousel-slide"
            ref={(el) => { slideRefs.current[8] = el }}
          >
            <div className="slide-inner slide-inner--stack">
              <div className="aguayo-stripe" aria-hidden="true" />
              <CtaSection
                onWatchTrailer={handleWatchTrailer}
                onGoToLevels={() => goToSlide(3)}
                onGoToBikes={() => goToSlide(4)}
                onModalChange={setModalOpen}
              />
              <Footer onSelectSlide={goToSlide} />
            </div>
          </div>
        </div>
      </main>

      <button
        type="button"
        className="carousel-arrow carousel-arrow--prev"
        onClick={prevSlide}
        aria-label="Diapositiva anterior"
      >
        <ChevronIcon direction="left" size={24} />
      </button>

      <button
        type="button"
        className="carousel-arrow carousel-arrow--next"
        onClick={nextSlide}
        aria-label="Siguiente diapositiva"
      >
        <ChevronIcon direction="right" size={24} />
      </button>

      <nav className="carousel-dock" aria-label="Control del carrusel">
        <div className="carousel-dock__progress" style={{ width: `${progressPct}%` }} />
        <div className="container carousel-dock__inner">
          <div className="carousel-dock__counter">
            <strong>
              {String(activeSlide + 1).padStart(2, '0')} / {String(SLIDES.length).padStart(2, '0')}
            </strong>
            <span>{SLIDES[activeSlide].navLabel}</span>
          </div>

          <div className="carousel-dots" role="tablist" aria-label="Diapositivas del sitio">
            {SLIDES.map((slide, idx) => (
              <button
                key={slide.id}
                type="button"
                role="tab"
                aria-selected={idx === activeSlide}
                className={`carousel-dot ${idx === activeSlide ? 'carousel-dot--active' : ''}`}
                onClick={() => goToSlide(idx)}
              >
                {slide.shortLabel}
              </button>
            ))}
          </div>

          <div className="carousel-dock__arrows">
            <button
              type="button"
              className="btn btn--ghost"
              onClick={prevSlide}
              aria-label="Diapositiva anterior"
            >
              <ChevronIcon direction="left" size={16} />
            </button>
            <button
              type="button"
              className="btn btn--ghost"
              onClick={nextSlide}
              aria-label="Siguiente diapositiva"
            >
              <ChevronIcon direction="right" size={16} />
            </button>
          </div>
        </div>
      </nav>
    </div>
  )
}

export default App
