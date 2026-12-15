import { defineConfig } from '@playwright/test'

if (process.env.EXAMSPHERE_BROWSER_TEST !== 'isolated') {
  throw new Error('Use tests/Run-Phase4.ps1 -Browser to configure the isolated PostgreSQL database.')
}

export default defineConfig({
  testDir: './e2e',
  timeout: 60000,
  workers: 1,
  use: {
    channel: 'chrome',
    baseURL: 'http://localhost:5174',
    trace: 'off',
    screenshot: 'off',
    video: 'off',
  },
  webServer: [
    {
      command: 'dotnet run --no-build --no-launch-profile --project ../backend --configuration ' +
        (process.env.EXAMSPHERE_TEST_CONFIGURATION === 'Release' ? 'Release' : 'Debug') + ' --urls http://localhost:5001',
      url: 'http://localhost:5001/api/health',
      env: { ASPNETCORE_ENVIRONMENT: 'Development', FrontendOrigin: 'http://localhost:5174', API_PORT: '5001' },
    },
    {
      command: 'npm run dev -- --port 5174',
      url: 'http://localhost:5174',
      env: { VITE_API_URL: 'http://localhost:5001' },
    },
  ],
})
