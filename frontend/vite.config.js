import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    // Any call to /api/... is forwarded to our C# API
    proxy: {
      "/api": "http://localhost:5103",
    },
  },
});