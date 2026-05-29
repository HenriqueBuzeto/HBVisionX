/**
 * Smooth Animations & Transitions - FASE 12.1.1
 * 
 * Animações suaves e transições premium para dashboard.
 * 
 * Foco:
 * - Fluidez operacional
 * - Feedback visual claro
 * - Transições naturais
 * - Performance otimizada
 */

/**
 * Durações de animação (em ms)
 */
export const AnimationDuration = {
  fast: 150,
  normal: 250,
  slow: 400,
  slower: 600
} as const;

/**
 * Curvas de easing
 */
export const Easing = {
  // Linear
  linear: 'linear',
  
  // Ease (suave)
  ease: 'ease',
  easeIn: 'ease-in',
  easeOut: 'ease-out',
  easeInOut: 'ease-in-out',
  
  // Custom premium
  premium: 'cubic-bezier(0.4, 0, 0.2, 1)',
  premiumIn: 'cubic-bezier(0.4, 0, 1, 1)',
  premiumOut: 'cubic-bezier(0, 0, 0.2, 1)',
  spring: 'cubic-bezier(0.175, 0.885, 0.32, 1.275)'
} as const;

/**
 * Transições CSS
 */
export const Transitions = {
  // Fade
  fade: `opacity ${AnimationDuration.normal}ms ${Easing.easeOut}`,
  fadeFast: `opacity ${AnimationDuration.fast}ms ${Easing.easeOut}`,
  fadeSlow: `opacity ${AnimationDuration.slow}ms ${Easing.easeOut}`,
  
  // Slide
  slideUp: `transform ${AnimationDuration.normal}ms ${Easing.premium}, opacity ${AnimationDuration.normal}ms ${Easing.easeOut}`,
  slideDown: `transform ${AnimationDuration.normal}ms ${Easing.premium}, opacity ${AnimationDuration.normal}ms ${Easing.easeOut}`,
  slideLeft: `transform ${AnimationDuration.normal}ms ${Easing.premium}, opacity ${AnimationDuration.normal}ms ${Easing.easeOut}`,
  slideRight: `transform ${AnimationDuration.normal}ms ${Easing.premium}, opacity ${AnimationDuration.normal}ms ${Easing.easeOut}`,
  
  // Scale
  scale: `transform ${AnimationDuration.normal}ms ${Easing.premium}`,
  scaleIn: `transform ${AnimationDuration.normal}ms ${Easing.premiumIn}`,
  scaleOut: `transform ${AnimationDuration.normal}ms ${Easing.premiumOut}`,
  
  // All
  all: `all ${AnimationDuration.normal}ms ${Easing.easeOut}`,
  allFast: `all ${AnimationDuration.fast}ms ${Easing.easeOut}`,
  allSlow: `all ${AnimationDuration.slow}ms ${Easing.easeOut}`
} as const;

/**
 * Classes de animação Tailwind
 */
export const AnimationClasses = {
  // Fade
  fade: {
    enter: 'opacity-0',
    enterActive: 'opacity-100 transition-opacity duration-250 ease-out',
    exit: 'opacity-100',
    exitActive: 'opacity-0 transition-opacity duration-250 ease-out'
  },
  
  // Slide
  slideUp: {
    enter: 'opacity-0 translate-y-4',
    enterActive: 'opacity-100 translate-y-0 transition-all duration-250 ease-out',
    exit: 'opacity-100 translate-y-0',
    exitActive: 'opacity-0 translate-y-4 transition-all duration-250 ease-out'
  },
  
  slideDown: {
    enter: 'opacity-0 -translate-y-4',
    enterActive: 'opacity-100 -translate-y-0 transition-all duration-250 ease-out',
    exit: 'opacity-100 -translate-y-0',
    exitActive: 'opacity-0 -translate-y-4 transition-all duration-250 ease-out'
  },
  
  // Scale
  scale: {
    enter: 'opacity-0 scale-95',
    enterActive: 'opacity-100 scale-100 transition-all duration-250 ease-out',
    exit: 'opacity-100 scale-100',
    exitActive: 'opacity-0 scale-95 transition-all duration-250 ease-out'
  },
  
  // Pulse (para status indicators)
  pulse: 'animate-pulse',
  
  // Spin (para loading)
  spin: 'animate-spin',
  
  // Bounce (para notificações)
  bounce: 'animate-bounce'
} as const;

/**
 * Animações personalizadas para componentes específicos
 */
export const ComponentAnimations = {
  // Card hover
  cardHover: {
    default: 'transition-all duration-250 ease-out',
    hover: 'transform hover:scale-[1.02] hover:shadow-lg'
  },
  
  // Button
  button: {
    default: 'transition-all duration-150 ease-out',
    hover: 'hover:scale-105 active:scale-95',
    focus: 'focus:ring-2 focus:ring-offset-2'
  },
  
  // Modal
  modal: {
    backdrop: 'transition-opacity duration-250 ease-out',
    content: 'transition-all duration-250 ease-out'
  },
  
  // Dropdown
  dropdown: {
    enter: 'opacity-0 scale-95',
    enterActive: 'opacity-100 scale-100 transition-all duration-150 ease-out',
    exit: 'opacity-100 scale-100',
    exitActive: 'opacity-0 scale-95 transition-all duration-150 ease-out'
  },
  
  // Tooltip
  tooltip: {
    enter: 'opacity-0 scale-95',
    enterActive: 'opacity-100 scale-100 transition-all duration-150 ease-out',
    exit: 'opacity-100 scale-100',
    exitActive: 'opacity-0 scale-95 transition-all duration-150 ease-out'
  },
  
  // Notification
  notification: {
    enter: 'opacity-0 translate-x-full',
    enterActive: 'opacity-100 translate-x-0 transition-all duration-300 ease-out',
    exit: 'opacity-100 translate-x-0',
    exitActive: 'opacity-0 translate-x-full transition-all duration-300 ease-out'
  },
  
  // Status indicator
  status: {
    pulse: 'animate-pulse',
    glow: 'shadow-lg shadow-current'
  },
  
  // Loading skeleton
  skeleton: {
    base: 'animate-pulse',
    shimmer: 'bg-gradient-to-r from-gray-200 via-gray-300 to-gray-200 bg-[length:200%_100%] animate-[shimmer_1.5s_infinite]'
  }
} as const;

/**
 * Keyframes personalizados (para adicionar ao tailwind.config.js)
 */
export const CustomKeyframes = {
  shimmer: {
    '0%': { backgroundPosition: '200% 0' },
    '100%': { backgroundPosition: '-200% 0' }
  },
  
  fadeInUp: {
    '0%': { opacity: '0', transform: 'translateY(10px)' },
    '100%': { opacity: '1', transform: 'translateY(0)' }
  },
  
  slideInRight: {
    '0%': { opacity: '0', transform: 'translateX(100%)' },
    '100%': { opacity: '1', transform: 'translateX(0)' }
  },
  
  scaleIn: {
    '0%': { opacity: '0', transform: 'scale(0.95)' },
    '100%': { opacity: '1', transform: 'scale(1)' }
  }
} as const;

/**
 * Hook personalizado para animações (para uso em componentes React)
 */
export const useAnimation = () => {
  return {
    durations: AnimationDuration,
    easing: Easing,
    transitions: Transitions,
    classes: AnimationClasses,
    components: ComponentAnimations
  };
};
