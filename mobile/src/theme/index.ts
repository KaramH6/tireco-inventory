// Neutrals are the exact values from the Figma wireframes (file 9A0aTE8zrGYW0FmIa1YhEQ).
// PLACEHOLDER: the accent and status hex values below are not in Figma (it is greyscale); the brief only
// names them (burnt orange, light amber, green/amber/red). Replace them here and nowhere else.
export const colors = {
  background: '#FAF7F2',
  surface: '#FFFFFF',
  surfaceMuted: '#F2F2F2',
  border: '#BDBDBD',
  text: '#212121',
  textMuted: '#757575',
  disabled: '#E0E0E0',
  primary: '#C2571A',
  primaryText: '#FFFFFF',
  selection: '#FCE8C3',
  success: '#2E7D32',
  warning: '#B26A00',
  danger: '#C62828',
} as const;

export const spacing = { xs: 6, sm: 10, md: 12, lg: 18, xl: 32 } as const;
export const radius = { sm: 2, pill: 999 } as const;

export const typography = {
  title: { fontSize: 24, lineHeight: 36, fontWeight: '700' },
  heading: { fontSize: 16, lineHeight: 24, fontWeight: '700' },
  body: { fontSize: 12, lineHeight: 18, fontWeight: '400' },
  input: { fontSize: 11, lineHeight: 16.5, fontWeight: '400' },
  label: { fontSize: 10, lineHeight: 15, fontWeight: '600' },
  button: { fontSize: 12, lineHeight: 18, fontWeight: '700' },
  caption: { fontSize: 9, lineHeight: 13.5, fontWeight: '400' },
} as const;
