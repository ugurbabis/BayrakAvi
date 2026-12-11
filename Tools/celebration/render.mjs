// Renders the celebration once per colour scheme and copies the frames into the app:
// Resources/Images/celebrate_<key>_00.png ... The keys and colours must match Services/ColorTheme.cs.
// Run: npm run frames
import { execFileSync } from "node:child_process";
import { mkdirSync, readdirSync, copyFileSync, rmSync, writeFileSync } from "node:fs";
import { join } from "node:path";

const themes = {
  green: "#4CC44C",
  blue: "#3B9CFF",
  purple: "#B77CFF",
  pink: "#FF5C8A",
  teal: "#2FD0C4",
};
const images = join("..", "..", "Resources", "Images");

for (const [key, color] of Object.entries(themes)) {
  const dir = join("out", key);
  rmSync(dir, { recursive: true, force: true });
  mkdirSync(dir, { recursive: true });
  const props = join("out", `${key}.json`);   // a file, not inline JSON: Windows mangles quotes on the command line
  writeFileSync(props, JSON.stringify({ color }));
  execFileSync(
    "npx",
    ["remotion", "render", "Celebration", dir, "--sequence", "--image-format=png", `--props=${props}`],
    { stdio: "inherit", shell: true },
  );
  for (const old of readdirSync(images).filter((f) => f.startsWith(`celebrate_${key}_`))) rmSync(join(images, old));
  const frames = readdirSync(dir).filter((f) => f.endsWith(".png")).sort();
  frames.forEach((f, i) => copyFileSync(join(dir, f), join(images, `celebrate_${key}_${String(i).padStart(2, "0")}.png`)));
  console.log(`${key}: ${frames.length} frames`);
}
