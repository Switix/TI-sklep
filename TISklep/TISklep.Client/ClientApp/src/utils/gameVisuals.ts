export interface CategoryVisual {
  icon: string
  color: string
  bgColor: string
}

const categoryMap: Record<string, CategoryVisual> = {
  strategiczne: {
    icon: 'mdi-chess-rook',
    color: 'indigo',
    bgColor: '#3730A3',
  },
  familijne: {
    icon: 'mdi-home-heart',
    color: 'amber-darken-2',
    bgColor: '#D97706',
  },
  imprezowe: {
    icon: 'mdi-party-popper',
    color: 'pink-darken-1',
    bgColor: '#BE185D',
  },
  kooperacyjne: {
    icon: 'mdi-handshake-outline',
    color: 'teal-darken-1',
    bgColor: '#0F766E',
  },
}

const defaultVisual: CategoryVisual = {
  icon: 'mdi-dice-multiple',
  color: 'primary',
  bgColor: '#334155',
}

export function getCategoryVisual(categoryName: string): CategoryVisual {
  const key = (categoryName || '').trim().toLowerCase()
  return categoryMap[key] ?? defaultVisual
}

const plnFormatter = new Intl.NumberFormat('pl-PL', {
  style: 'currency',
  currency: 'PLN',
  minimumFractionDigits: 2,
})

export function formatPrice(value: number): string {
  return plnFormatter.format(value || 0)
}
