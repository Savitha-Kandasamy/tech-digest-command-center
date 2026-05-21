import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import { VitePWA } from "vite-plugin-pwa";

export default defineConfig({
  plugins: [
    react(),
    VitePWA({
      registerType: "autoUpdate",
      includeAssets: ["favicon.svg"],
      manifest: {
        name: "Tech Digest",
        short_name: "TechDigest",
        description: "Curated tech updates delivered daily to your inbox.",
        theme_color: "#0f172a",
        background_color: "#020617",
        display: "standalone",
        start_url: "/",
        icons: [
          { src: "/favicon.svg", sizes: "192x192", type: "image/svg+xml", purpose: "any maskable" },
          { src: "/favicon.svg", sizes: "512x512", type: "image/svg+xml", purpose: "any maskable" }
        ]
      }
    }),
  ],
  server: {
    port: 5173,
    proxy: {
      "/api": { target: "http://localhost:5231", changeOrigin: true, secure: false },
    },
  },
});
