# ferreteria-app (Angular 21 PWA)

`npm start` levanta http://localhost:4200 y reenvía `/api` a la API local (http://localhost:5080) mediante `proxy.conf.json`.
`vercel.json` define el reenvío de `/api` en Vercel: reemplazar la URL de la API al desplegar (P8).

Nota: instalar siempre con el `package-lock.json` incluido (`npm install` o `npm ci`). npm 10.9 falla al resolver
desde cero una dependencia opcional de `jsdom` ("Cannot read properties of null (reading 'edgesOut')");
para agregar paquetes nuevos se recomienda npm 11 (`npm install -g npm@11`).
