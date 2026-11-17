export default {
  '/api/**': {
    target: 'http://localhost:5021',
    changeOrigin: true,
    rewrite: (path) => path.replace(/^\/api/, '')
  }
};