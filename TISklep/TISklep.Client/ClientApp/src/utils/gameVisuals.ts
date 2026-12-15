export interface CategoryVisual {
  icon: string
  color: string
  gradient: string
}

const categoryMap: Record<string, CategoryVisual> = {
  strategiczne: {
    icon: 'mdi-chess-rook',
    color: 'indigo',
    gradient: 'linear-gradient(135deg, #4338CA 0%, #6366F1 55%, #818CF8 100%)',
  },
  familijne: {
    icon: 'mdi-home-heart',
    color: 'amber-darken-2',
    gradient: 'linear-gradient(135deg, #D97706 0%, #F59E0B 60%, #FBBF24 100%)',
  },
  imprezowe: {
    icon: 'mdi-party-popper',
    color: 'pink-darken-1',
    gradient: 'linear-gradient(135deg, #BE185D 0%, #EC4899 60%, #F472B6 100%)',
  },
  kooperacyjne: {
    icon: 'mdi-handshake-outline',
    color: 'teal-darken-1',
    gradient: 'linear-gradient(135deg, #0F766E 0%, #14B8A6 60%, #2DD4BF 100%)',
  },
}

const defaultVisual: CategoryVisual = {
  icon: 'mdi-dice-multiple',
  color: 'primary',
  gradient: 'linear-gradient(135deg, #334155 0%, #4F46E5 100%)',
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
