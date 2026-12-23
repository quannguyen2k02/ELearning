import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

export default defineConfig({
  plugins: [vue()],
  server: {
    port: 5173,
    proxy: {
      // Đổi port nếu API chạy port khác (xem src/ELearning.API/Properties/launchSettings.json)
      // '/api': { target: 'http://localhost:5080', changeOrigin: true }
      '/api': { target: 'http://10.69.230.66:8075', changeOrigin: true }
    }
  }
})
  