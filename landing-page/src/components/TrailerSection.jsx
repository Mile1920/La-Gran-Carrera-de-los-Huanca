import { useEffect, useRef, useState } from 'react'
import { TRAILER_DATA } from '../data/gameData'
import { PauseIcon, PlayIcon, VolumeIcon } from './Icons'

export function TrailerSection({ isActiveSlide, playSignal }) {
  const [isPlaying, setIsPlaying] = useState(false)
  const [isMuted, setIsMuted] = useState(false)
  const [currentTime, setCurrentTime] = useState(0)
  const [duration, setDuration] = useState(60)

  const containerRef = useRef(null)
  const videoRef = useRef(null)

  useEffect(() => {
    if (!isActiveSlide && videoRef.current && !videoRef.current.paused) {
      videoRef.current.pause()
    }
  }, [isActiveSlide])

  useEffect(() => {
    if (!playSignal) return
    const timer = setTimeout(() => {
      const video = videoRef.current
      if (!video) return
      video.play().catch(() => {})
    }, 320)
    return () => clearTimeout(timer)
  }, [playSignal])

  const togglePlay = () => {
    const video = videoRef.current
    if (!video) return
    if (video.paused) {
      video.play().catch(() => {})
    } else {
      video.pause()
    }
  }

  const toggleMute = () => {
    const video = videoRef.current
    const nextMuted = !isMuted
    setIsMuted(nextMuted)
    if (video) {
      video.muted = nextMuted
    }
  }

  const handleScrub = (nextVal) => {
    const video = videoRef.current
    const num = Number(nextVal)
    setCurrentTime(num)
    if (video) {
      video.currentTime = num
    }
  }

  const handleFullscreen = () => {
    const el = containerRef.current
    if (!el) return
    if (document.fullscreenElement) {
      document.exitFullscreen().catch(() => {})
    } else if (el.requestFullscreen) {
      el.requestFullscreen().catch(() => {})
    }
  }

  const formatTime = (sec) => {
    const safe = Number.isFinite(sec) ? sec : 0
    const mins = Math.floor(safe / 60)
    const secs = Math.floor(safe % 60)
    return `${String(mins).padStart(2, '0')}:${String(secs).padStart(2, '0')}`
  }

  return (
    <section id="trailer" className="slide-inner section--forest">
      <div className="container">
        <div className="section-header section-header--center" style={{ marginBottom: '1.25rem' }}>
          <span className="eyebrow">Diapositiva 08 · Tráiler oficial</span>
          <h2 className="section-title">
            {TRAILER_DATA.title}
          </h2>
          <p className="section-lead">{TRAILER_DATA.subtitle}</p>
        </div>

        <div ref={containerRef} className="trailer-shell">
          <div className="trailer-viewport">
            <video
              ref={videoRef}
              className="trailer-video"
              src={TRAILER_DATA.videoSrc}
              poster={TRAILER_DATA.posterSrc}
              muted={isMuted}
              playsInline
              preload="metadata"
              onClick={togglePlay}
              onLoadedMetadata={(e) => {
                if (Number.isFinite(e.currentTarget.duration)) {
                  setDuration(e.currentTarget.duration)
                }
              }}
              onTimeUpdate={(e) => setCurrentTime(e.currentTarget.currentTime)}
              onPlay={() => setIsPlaying(true)}
              onPause={() => setIsPlaying(false)}
              onEnded={() => setIsPlaying(false)}
            />

            {!isPlaying && (
              <button
                type="button"
                className="trailer-play-center"
                aria-label="Reproducir tráiler oficial"
                onClick={togglePlay}
              >
                <PlayIcon size={34} />
              </button>
            )}
          </div>

          <div className="trailer-controls">
            <div className="trailer-bar-row">
              <button
                type="button"
                className="btn btn--ghost"
                onClick={togglePlay}
                aria-label={isPlaying ? 'Pausar tráiler' : 'Reproducir tráiler'}
              >
                {isPlaying ? <PauseIcon size={16} /> : <PlayIcon size={16} />}
                {isPlaying ? 'Pausar' : 'Reproducir'}
              </button>

              <input
                type="range"
                min={0}
                max={duration || 60}
                step={0.2}
                value={currentTime}
                aria-label="Progreso del video"
                className="trailer-scrubber"
                onChange={(e) => handleScrub(e.target.value)}
              />

              <span style={{ fontSize: '0.82rem', color: 'var(--text-secondary)', minWidth: '5.5rem', textAlign: 'right' }}>
                {formatTime(currentTime)} / {formatTime(duration)}
              </span>

              <button
                type="button"
                className="btn btn--ghost"
                onClick={toggleMute}
                aria-label={isMuted ? 'Activar sonido' : 'Silenciar video'}
              >
                <VolumeIcon muted={isMuted} size={16} />
              </button>

              <button
                type="button"
                className="btn btn--ghost"
                onClick={handleFullscreen}
              >
                Pantalla completa
              </button>
            </div>

            <p className="trailer-status-note">
              Video oficial cargado desde <code>public/video/Teaser_Huancas_60s_Gameplay_Real (1).mp4</code>.
            </p>
          </div>
        </div>
      </div>
    </section>
  )
}
