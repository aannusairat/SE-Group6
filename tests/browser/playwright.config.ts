import { defineConfig } from '@playwright/test'

if (!process.env.MMS_QA_PASSWORD) throw new Error('Set MMS_QA_PASSWORD, or run tests/visual-review/start.ps1 -Test.')

const width = (name: string, viewport: { width: number; height: number }, testIgnore: RegExp[] = []) => ({
  name, dependencies: ['sign-in'], testIgnore, use: { viewport, hasTouch: viewport.width < 1024 },
})
const accessibility = /accessibility\.spec/
const keyboard = /keyboard\.spec/
// MMS allows 20 sign-in and password attempts per minute. The seed uses 4, the setup 3 and each account test 4.
// Two widths cover both navigation layouts and leave five attempts spare.
const account = /account\.spec/

export default defineConfig({
  testDir: 'specs',
  outputDir: 'test-results',
  fullyParallel: true,
  forbidOnly: true,
  workers: 6,
  timeout: 60_000,
  expect: { timeout: 10_000 },
  reporter: 'list',
  use: {
    baseURL: 'https://localhost:5173',
    channel: 'chrome',
    actionTimeout: 10_000,
    screenshot: 'only-on-failure',
  },
  projects: [
    { name: 'sign-in', testMatch: /sign-in\.setup\.ts/ },
    width('phone-360', { width: 360, height: 800 }, [accessibility, keyboard, account]),
    width('phone-390', { width: 390, height: 844 }, [keyboard]),
    width('tablet-768', { width: 768, height: 1024 }, [keyboard, account]),
    width('desktop-1280', { width: 1280, height: 800 }),
    width('wide-1920', { width: 1920, height: 1080 }, [accessibility, keyboard, account]),
  ],
})
