import React from "react";
import { AbsoluteFill, Easing, interpolate, useCurrentFrame, useVideoConfig } from "remotion";

// The "flag found" burst, drawn on a transparent square and played in the app as PNG frames over the hole
// (see HoleView.CelebrateAsync). Kept quiet on purpose: one ring, a few sparks, four twinkles, then nothing.

export type CelebrationProps = { color: string };

const SPARKS = 12;
const TWINKLES = [
  { angle: -60, dist: 0.36, delay: 7, size: 0.085 },
  { angle: 25, dist: 0.4, delay: 10, size: 0.06 },
  { angle: 150, dist: 0.34, delay: 12, size: 0.07 },
  { angle: 215, dist: 0.41, delay: 9, size: 0.05 },
];

const out = Easing.out(Easing.cubic);

export const Celebration: React.FC<CelebrationProps> = ({ color }) => {
  const frame = useCurrentFrame();
  const { width } = useVideoConfig();
  const c = width / 2;
  const at = (from: number, to: number, a: number, b: number, easing = out) =>
    interpolate(frame, [from, to], [a, b], { extrapolateLeft: "clamp", extrapolateRight: "clamp", easing });

  // a soft glow that swells and fades
  const glowR = at(0, 18, width * 0.08, width * 0.34);
  const glowO = at(0, 6, 0, 0.45, Easing.linear) * at(6, 26, 1, 0);

  // the main ring in the accent colour, and a thin white one just behind it
  const ringR = at(0, 24, width * 0.1, width * 0.46);
  const ringW = at(0, 24, width * 0.035, 1);
  const ringO = at(14, 26, 1, 0, Easing.linear);
  const ring2R = at(4, 28, width * 0.08, width * 0.4);
  const ring2O = at(4, 8, 0, 0.8, Easing.linear) * at(18, 30, 1, 0, Easing.linear);

  return (
    <AbsoluteFill>
      <svg width={width} height={width} viewBox={`0 0 ${width} ${width}`}>
        <defs>
          <radialGradient id="glow">
            <stop offset="0%" stopColor={color} stopOpacity={1} />
            <stop offset="100%" stopColor={color} stopOpacity={0} />
          </radialGradient>
        </defs>

        <circle cx={c} cy={c} r={glowR} fill="url(#glow)" opacity={glowO} />
        <circle cx={c} cy={c} r={ringR} fill="none" stroke={color} strokeWidth={ringW} opacity={ringO} />
        <circle cx={c} cy={c} r={ring2R} fill="none" stroke="#FFFFFF" strokeWidth={1.5} opacity={ring2O} />

        {Array.from({ length: SPARKS }, (_, i) => {
          const angle = (i / SPARKS) * Math.PI * 2 + (i % 2 ? 0.12 : 0);
          const start = 2 + (i % 3);
          const head = at(start, start + 16, width * 0.14, width * (i % 2 ? 0.4 : 0.47));
          const len = at(start, start + 16, width * 0.09, 0);
          const tail = head - len;
          const o = at(start, start + 3, 0, 1, Easing.linear) * at(start + 10, start + 16, 1, 0, Easing.linear);
          const cos = Math.cos(angle);
          const sin = Math.sin(angle);
          return (
            <line
              key={i}
              x1={c + cos * tail}
              y1={c + sin * tail}
              x2={c + cos * head}
              y2={c + sin * head}
              stroke={i % 2 ? "#FFFFFF" : color}
              strokeWidth={width * 0.016}
              strokeLinecap="round"
              opacity={o}
            />
          );
        })}

        {TWINKLES.map((t, i) => {
          const s = interpolate(frame, [t.delay, t.delay + 7, t.delay + 18], [0, 1, 0], {
            extrapolateLeft: "clamp",
            extrapolateRight: "clamp",
            easing: Easing.inOut(Easing.sin),
          });
          const a = (t.angle * Math.PI) / 180;
          const x = c + Math.cos(a) * width * t.dist;
          const y = c + Math.sin(a) * width * t.dist;
          const r = width * t.size * s;
          const w = r * 0.22;
          // a four-pointed star: two thin diamonds
          const d = `M ${x} ${y - r} L ${x + w} ${y - w} L ${x + r} ${y} L ${x + w} ${y + w} L ${x} ${y + r} L ${x - w} ${y + w} L ${x - r} ${y} L ${x - w} ${y - w} Z`;
          return <path key={i} d={d} fill={i % 2 ? color : "#FFFFFF"} />;
        })}
      </svg>
    </AbsoluteFill>
  );
};
