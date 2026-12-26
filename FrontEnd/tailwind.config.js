/** @type {import('tailwindcss').Config} */
export default {
  content: [
    "./index.html",
    "./src/**/*.{js,ts,jsx,tsx}",
  ],
  theme: {
    extend: {
      colors: {
        canvas: '#F8F9FC',
        sidebar: {
          DEFAULT: '#111827',
          hover: '#1F2937',
          active: '#1E293B',
          border: '#1F2937',
          text: '#9CA3AF',
          textActive: '#FFFFFF',
        },
        primary: {
          50: '#EEF0FF',
          100: '#E0E3FF',
          200: '#C7CBFE',
          300: '#A4ACFD',
          400: '#7F85FB',
          500: '#635BFF', // Primary accent
          600: '#5245E5',
          700: '#4334C8',
          800: '#372AA4',
          900: '#2E2582',
        },
        slate: {
          text: '#0F172A',
          secondary: '#64748B',
          border: '#E2E8F0',
          card: '#FFFFFF',
        }
      },
      fontFamily: {
        sans: ['Inter', 'system-ui', '-apple-system', 'BlinkMacSystemFont', 'Segoe UI', 'Roboto', 'sans-serif'],
      },
      boxShadow: {
        'subtle': '0 1px 3px 0 rgba(0, 0, 0, 0.05), 0 1px 2px -1px rgba(0, 0, 0, 0.05)',
        'card': '0 2px 6px -1px rgba(0, 0, 0, 0.06), 0 1px 4px -2px rgba(0, 0, 0, 0.04)',
        'float': '0 10px 25px -5px rgba(15, 23, 42, 0.08), 0 8px 10px -6px rgba(15, 23, 42, 0.04)',
      },
      borderRadius: {
        'card': '14px',
        'bubble': '16px',
        'pill': '9999px',
      }
    },
  },
  plugins: [],
}
