import { defineConfig } from 'astro/config';
import react from '@astrojs/react';
import starlight from '@astrojs/starlight';
import tailwindcss from '@tailwindcss/vite';
import mermaid from 'astro-mermaid';

export default defineConfig({
  site: 'https://fitnesshome.nethmina.me',
  vite: {
    plugins: [tailwindcss()],
  },
  integrations: [
    react(),
    mermaid({
      autoTheme: true,
    }),
    starlight({
      title: 'FitnessHome',
      description: 'Windows desktop gym management built on .NET 10, WinForms, EF Core 10, and SQL Server Express.',
      logo: {
        src: './src/assets/logo.png',
        alt: 'FitnessHome logo',
        replacesTitle: false,
      },
      social: [
        {
          icon: 'github',
          label: 'GitHub',
          href: 'https://github.com/thisalneth/fitnesshome',
        },
      ],
      customCss: [
        '@fontsource/rajdhani/600.css',
        '@fontsource/rajdhani/700.css',
        '@fontsource/geist/400.css',
        '@fontsource/geist/500.css',
        '@fontsource/geist/600.css',
        '@fontsource/geist/700.css',
        './src/styles/tailwind.css',
        './src/styles/tokens.css',
        './src/styles/motion.css',
        './src/styles/starlight-theme.css',
      ],
      components: {
        Header: './src/components/StarlightHeader.astro',
      },
      sidebar: [
        {
          label: 'Guides',
          items: [
            { label: 'Documentation hub', slug: 'guides' },
            { label: 'Local development', slug: 'guides/local-development' },
            { label: 'Docker SQL Server', slug: 'guides/docker-sql-server' },
            { label: 'Demo accounts and test cards', slug: 'guides/demo-accounts' },
            { label: 'Visual Studio WinForms Designer', slug: 'guides/winforms-designer' },
          ],
        },
        {
          label: 'Features',
          items: [
            { label: 'Feature overview', slug: 'features' },
            { label: 'Onboarding and authentication', slug: 'features/onboarding' },
            { label: 'Member portal', slug: 'features/member-portal' },
            { label: 'Trainer portal', slug: 'features/trainer-portal' },
            { label: 'Administrator portal', slug: 'features/admin-portal' },
            { label: 'Fitness domain and group packing', slug: 'features/fitness-domain' },
          ],
        },
        {
          label: 'Architecture',
          items: [
            { label: 'System architecture', slug: 'architecture' },
            { label: 'Database and EF Core 10', slug: 'architecture/database' },
            { label: 'Security model', slug: 'architecture/security' },
          ],
        },
        {
          label: 'Runbooks',
          items: [
            { label: 'Production deployment', slug: 'runbooks/deployment' },
            { label: 'Backups and disaster recovery', slug: 'runbooks/backups-and-recovery' },
            { label: 'Headless CLI reference', slug: 'runbooks/cli-reference' },
          ],
        },
        {
          label: 'Release history',
          items: [
            { label: 'Changelog', slug: 'changelog' },
          ],
        },
      ],
    }),
  ],
});
