/** @type {import('tailwindcss').Config} */
export default {
  content: ["./index.html", "./src/**/*.{js,jsx,ts,tsx}"],
  darkMode: "class",
  theme: {
    extend: {
      colors: {
        // Warm Notion-style palette
        paper: {
          50: "#fafaf7",
          100: "#f5f4ef",
          200: "#ebe8df",
          300: "#dad6c9",
        },
        ink: {
          900: "#2d2926",
          700: "#4a4641",
          500: "#6b6863",
          400: "#9a9690",
          300: "#bdb9b1",
        },
        sage: {
          DEFAULT: "#6b9080",
          dark: "#557566",
          light: "#a4c3a2",
          tint: "#e8efe8",
        },
        terra: { DEFAULT: "#d4837a", tint: "#f5e3df" },
        amber: { DEFAULT: "#d4a574", tint: "#f5ecdb" },
        night: {
          900: "#1a1a18",
          800: "#252521",
          700: "#34332e",
          600: "#4a4842",
        },
      },
      fontFamily: {
        sans: ["Inter", "Segoe UI", "system-ui", "-apple-system", "sans-serif"],
        serif: ["Lora", "Charter", "Georgia", "serif"],
        mono: ["JetBrains Mono", "SF Mono", "Menlo", "monospace"],
      },
      boxShadow: {
        card: "0 1px 2px rgba(45, 41, 38, 0.04), 0 0 0 1px rgba(45, 41, 38, 0.04)",
        "card-hover": "0 4px 12px rgba(45, 41, 38, 0.08), 0 0 0 1px rgba(45, 41, 38, 0.06)",
      },
    },
  },
  plugins: [],
};
