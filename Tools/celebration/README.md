# Celebration (Remotion)

The burst played over the hole when the flag is found: a ring, a few sparks and four twinkles,
1 second (30 frames at 30 fps), on a transparent background.

- `src/Celebration.tsx`: the animation. `src/Root.tsx`: the composition (320x320).
- `render.mjs`: renders it once per colour scheme and copies the frames to
  `Resources/Images/celebrate_<key>_00.png` ... `_29.png`. The keys and colours must match `Services/ColorTheme.cs`.

```console
npm i
npm run dev      # preview in Remotion Studio
npm run frames   # render all five colours into the app
```

The app plays the frames in `Controls/HoleView.xaml.cs` (`PlayCelebration`).
