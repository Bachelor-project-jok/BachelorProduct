# End to end tests with playwritght
run all tests
```powershell
npm test
```
run specific file:
```powershell
npm test cars.spec.ts
```

run test with ui
```powershell
npm run test:ui
```
run tests headed
```powershell
npm run test:headed
```
## creating project
```powershell
npm init -y
npm pkg set type=module
npm install --save-dev @playwright/test typescript@latest @types/node
npx playwright install chromium
```

add shortcuts to scripts in pakage.json
```powershell
npm pkg set "scripts.test=playwright test"
npm pkg set "scripts.test:ui=playwright test --ui"
npm pkg set "scripts.test:headed=playwright test --headed"
```

create playwright.config.ts and tsconfig.json gitignore
