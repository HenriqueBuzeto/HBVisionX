/** @type {import('next').NextConfig} */
const nextConfig = {
  reactStrictMode: true,
  transpilePackages: ["geist"],
  images: {
    remotePatterns: [
      {
        protocol: "https",
        hostname: "images.unsplash.com"
      },
      {
        protocol: "https",
        hostname: "source.unsplash.com"
      }
    ]
  },
  experimental: {
    optimizePackageImports: ['lucide-react']
  },
  webpack: (config, { dev }) => {
    // Evita corrupção de cache/chunks no Windows em modo dev
    if (dev) {
      config.cache = false;
      // Ignora arquivos do sistema Windows que geram erros EINVAL no Watchpack
      config.watchOptions = {
        ...config.watchOptions,
        ignored: [
          '**/node_modules/**',
          '**/DumpStack.log.tmp',
          '**/swapfile.sys',
          '**/pagefile.sys',
          '**/hiberfil.sys'
        ]
      };
    }
    return config;
  }
};

export default nextConfig;

