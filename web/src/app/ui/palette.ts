// Product colours for the 3D view and its legend. Ten hues that stay apart from each other on both themes;
// the label on each unit picks dark or light text by contrast.
export const PRODUCT_COLORS = [
  '#5B8DEF',
  '#F2A65A',
  '#B48CF2',
  '#E86F7C',
  '#4FC1C9',
  '#E3C75A',
  '#8BC36A',
  '#F08BC1',
  '#A3ADBA',
  '#C9895A',
] as const;

export const productColor = (index: number) => PRODUCT_COLORS[index % PRODUCT_COLORS.length];

/** Black or white, whichever reads better on the colour. */
export function textOn(hex: string): string {
  const [r, g, b] = [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16) / 255);
  const lin = (c: number) => (c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4);
  const luminance = 0.2126 * lin(r) + 0.7152 * lin(g) + 0.0722 * lin(b);
  return luminance > 0.25 ? '#0B0F0E' : '#FFFFFF';
}
