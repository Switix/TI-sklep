import '@mdi/font/css/materialdesignicons.css'
import 'vuetify/styles'
import { createVuetify, type ThemeDefinition } from 'vuetify'

const boardLight: ThemeDefinition = {
  dark: false,
  colors: {
    background: '#F8FAFC',
    surface: '#FFFFFF',
    primary: '#4F46E5',
    secondary: '#D97706',
    accent: '#0D9488',
    error: '#DC2626',
    info: '#0284C7',
    success: '#16A34A',
    warning: '#EA580C',
  },
}

const boardDark: ThemeDefinition = {
  dark: true,
  colors: {
    background: '#0F172A',
    surface: '#1E293B',
    primary: '#818CF8',
    secondary: '#F59E0B',
    accent: '#2DD4BF',
    error: '#EF4444',
    info: '#38BDF8',
    success: '#16A34A',
    warning: '#EA580C',
  },
}

const savedTheme =
  typeof window !== 'undefined' && localStorage.getItem('tisklep-theme') === 'boardDark'
    ? 'boardDark'
    : 'boardLight'

export const vuetify = createVuetify({
  theme: {
    defaultTheme: savedTheme,
    themes: {
      boardLight,
      boardDark,
    },
  },
  defaults: {
    VBtn: {
      rounded: 'lg',
    },
    VCard: {
      rounded: 'xl',
    },
    VTextField: {
      variant: 'outlined',
      density: 'comfortable',
    },
    VSelect: {
      variant: 'outlined',
      density: 'comfortable',
    },
    VTextarea: {
      variant: 'outlined',
      density: 'comfortable',
    },
  },
})
