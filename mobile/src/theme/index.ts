// Colours measured from the final mockups; neutrals and spacing follow the Figma wireframes (file 9A0aTE8zrGYW0FmIa1YhEQ).
// The muted text value is approximate. Change colours here and nowhere else.
export const colors = {
  background: '#F8F4EE',
  surface: '#FFFFFF',
  surfaceMuted: '#F2F2F2',
  border: '#BDBDBD',
  text: '#212121',
  textMuted: '#989FA7',
  disabled: '#E0E0E0',
  primary: '#A44C04',
  primaryText: '#FFFFFF',
  selection: '#EEB666',
  charcoal: '#4C443C',
  success: '#418955',
  successBg: '#E5F4E9',
  warning: '#A07B0A',
  warningBg: '#FFF4CC',
  danger: '#BC3E38',
  dangerBg: '#FCE8E6',
} as const;

export const spacing = { xs: 6, sm: 10, md: 12, lg: 18, xl: 32 } as const;
export const radius = { sm: 8, md: 12, pill: 999 } as const;

export const typography = {
  title: { fontSize: 26, lineHeight: 39, fontWeight: '700' },
  heading: { fontSize: 18, lineHeight: 27, fontWeight: '700' },
  body: { fontSize: 14, lineHeight: 21, fontWeight: '400' },
  input: { fontSize: 13, lineHeight: 19.5, fontWeight: '400' },
  label: { fontSize: 12, lineHeight: 18, fontWeight: '600' },
  button: { fontSize: 14, lineHeight: 21, fontWeight: '700' },
  caption: { fontSize: 11, lineHeight: 16.5, fontWeight: '400' },
} as const;
