import { Composition } from "remotion";
import { Celebration, CelebrationProps } from "./Celebration";

// 30 frames at 30 fps (1 s), transparent. Rendered once per colour scheme by render.ps1.
export const RemotionRoot: React.FC = () => {
  return (
    <Composition
      id="Celebration"
      component={Celebration}
      durationInFrames={30}
      fps={30}
      width={320}
      height={320}
      defaultProps={{ color: "#4CC44C" } satisfies CelebrationProps}
    />
  );
};
