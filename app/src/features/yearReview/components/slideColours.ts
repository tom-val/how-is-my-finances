/** Top and bottom colour of each slide. Every one keeps white text at 4.5:1 or better. */
export const SLIDE_COLOURS = {
  cover: ["#0b3b4a", "#0f766e"],
  total: ["#7c2d12", "#b45309"],
  categories: ["#14532d", "#15803d"],
  months: ["#1e3a8a", "#1d4ed8"],
  vendor: ["#831843", "#be185d"],
  purchases: ["#3b0764", "#7e22ce"],
  planned: ["#134e4a", "#0f766e"],
  changes: ["#7f1d1d", "#b91c1c"],
  finish: ["#0b3b4a", "#155e75"],
} as const satisfies Record<string, readonly [string, string]>;

export type SlideKey = keyof typeof SLIDE_COLOURS;
