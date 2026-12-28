import React from 'react';
import { AbsoluteFill, Sequence, OffthreadVideo, Audio, Img, staticFile, interpolate, useCurrentFrame, useVideoConfig } from 'remotion';
import props from './props.json';

// The site's tokens (Website/src/index.css): primary blue, ink, soft tint.
const BRAND = '#2457d6', SOFT = '#9ec5ff', INK = '#0f1b3d', PAPER = '#f6f7f9';
const FONT = `system-ui,-apple-system,'Segoe UI',Roboto,sans-serif`;

const Card: React.FC<{ id: string; square: boolean }> = ({ id, square }) => {
  const f = useCurrentFrame(); const o = interpolate(f, [0, 14], [0, 1], { extrapolateRight: 'clamp' });
  const y = interpolate(f, [0, 20], [24, 0], { extrapolateRight: 'clamp' });
  const first = id === 's1';
  return (
    <AbsoluteFill style={{ background: `radial-gradient(circle at 20% 15%, #4b7bf0 0%, ${BRAND} 45%, #14308a 100%)`, color: '#fff', fontFamily: FONT, alignItems: 'center', justifyContent: 'center', textAlign: 'center', padding: square ? 90 : 160 }}>
      <div style={{ opacity: o, transform: `translateY(${y}px)`, display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 36 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 22 }}>
          <Img src={staticFile('logo.svg')} style={{ width: square ? 84 : 110, height: square ? 84 : 110 }} />
          <span style={{ fontSize: square ? 72 : 96, fontWeight: 700, letterSpacing: -2 }}>Shift Marketplace</span>
        </div>
        {first ? (
          <div style={{ fontSize: square ? 64 : 84, fontWeight: 700, lineHeight: 1.08, letterSpacing: -1.5 }}>Fill every shift.<br /><span style={{ color: SOFT }}>See every dollar.</span></div>
        ) : (
          <>
            <div style={{ fontSize: square ? 84 : 116, fontWeight: 700, color: SOFT, letterSpacing: -2 }}>shiftmarketplace.cc</div>
            <div style={{ fontSize: square ? 38 : 46, opacity: 0.92 }}>The per diem marketplace for nurses and therapists</div>
          </>
        )}
      </div>
    </AbsoluteFill>
  );
};

const Chrome: React.FC<{ s: any; square: boolean }> = ({ s, square }) => (
  <>
    {s.section ? (
      <div style={{ position: 'absolute', top: 36, left: 36, fontFamily: FONT, fontWeight: 600, fontSize: 26, color: '#fff', background: BRAND, padding: '10px 22px', borderRadius: 999, boxShadow: '0 6px 20px rgba(0,0,0,.25)' }}>{s.section}</div>
    ) : null}
    <div style={{ position: 'absolute', left: 0, right: 0, bottom: square ? 90 : 60, display: 'flex', justifyContent: 'center' }}>
      <div style={{ fontFamily: FONT, fontWeight: 600, fontSize: square ? 48 : 46, color: '#fff', background: 'rgba(15,27,61,.88)', padding: '16px 34px', borderRadius: 18, maxWidth: '86%', textAlign: 'center', boxShadow: '0 10px 30px rgba(0,0,0,.35)' }}>{s.caption}</div>
    </div>
  </>
);

// A desktop capture fills the frame; a phone capture (390x844) sits inside a device bezel over a blurred, tinted backdrop.
const Clip: React.FC<{ s: any; square: boolean }> = ({ s, square }) => {
  const f = useCurrentFrame(); const { durationInFrames: d, height } = useVideoConfig();
  const fade = interpolate(f, [0, 8, d - 8, d], [0, 1, 1, 0], { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' });
  const zoom = interpolate(f, [0, d], [1.0, 1.035]);
  if (s.phone) {
    const phoneH = Math.round(height * (square ? 0.66 : 0.72));
    const phoneW = Math.round(phoneH * (390 / 844));
    const bezel = Math.round(phoneH * 0.022);
    return (
      <AbsoluteFill style={{ background: INK, opacity: fade }}>
        <AbsoluteFill style={{ background: `linear-gradient(135deg, ${BRAND} 0%, ${INK} 85%)`, opacity: 0.9 }} />
        <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', paddingBottom: square ? 190 : 150 }}>
          <div style={{ width: phoneW + bezel * 2, height: phoneH + bezel * 2, background: '#05070f', borderRadius: Math.round(phoneH * 0.075), padding: bezel, boxShadow: '0 30px 80px rgba(0,0,0,.55)', transform: `scale(${zoom})` }}>
            <div style={{ width: phoneW, height: phoneH, borderRadius: Math.round(phoneH * 0.055), overflow: 'hidden', background: PAPER }}>
              <OffthreadVideo src={staticFile(s.clip)} style={{ width: '100%', height: '100%', objectFit: 'cover' }} muted />
            </div>
          </div>
        </AbsoluteFill>
        <Chrome s={s} square={square} />
      </AbsoluteFill>
    );
  }
  return (
    <AbsoluteFill style={{ background: INK, opacity: fade }}>
      <AbsoluteFill style={{ transform: `scale(${zoom})`, transformOrigin: '50% 40%' }}>
        {square
          ? <OffthreadVideo src={staticFile(s.clip)} style={{ position: 'absolute', height: '100%', left: '50%', transform: 'translateX(-50%)', width: 'auto' }} muted />
          : <OffthreadVideo src={staticFile(s.clip)} style={{ width: '100%', height: '100%', objectFit: 'cover' }} muted />}
      </AbsoluteFill>
      <Chrome s={s} square={square} />
    </AbsoluteFill>
  );
};

export const Video: React.FC<{ cut: string }> = ({ cut }) => {
  const p = (props as any)[cut]; const square = p.w === p.h;
  return (
    <AbsoluteFill style={{ background: INK }}>
      {p.scenes.map((s: any) => (
        <Sequence key={s.id} from={s.from} durationInFrames={s.frames}>
          {s.card ? <Card id={s.id} square={square} /> : <Clip s={s} square={square} />}
          {s.audio ? <Audio src={staticFile(s.audio)} /> : null}
        </Sequence>
      ))}
    </AbsoluteFill>
  );
};
