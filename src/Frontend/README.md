# Frontend

A web page for the API, built with React, TypeScript and Vite. All users can log in and see the cars.
Admins can create, edit and delete cars. Normal users have a wishlist.

## Install first
**Node.js 22.22 or newer.** The newest LTS version is recommended:

```powershell
winget install --id OpenJS.NodeJS.LTS
```

## First time
Install the frontend's packages. Run this from the **repository root**:

```powershell
cd src\Frontend
npm install
```

Run `npm install` again whenever `package.json` has changed, for example after a `git pull`.

## Run it
```powershell
cd src\Frontend
npm run dev
```

Open http://localhost:3000. Stop with `Ctrl + C`.

## Log in

| Username | Password | Role |
| --- | --- | --- |
| `user1` | `password1` | Admin: create, edit and delete cars |
| `user2` | `password2` | Normal user: has a wishlist |
| `user3` | `password3` | Normal user: has a wishlist |

## Commands
Run these in `src/Frontend`:

| Command | What it does |
| --- | --- |
| `npm install` | Downloads the packages into `node_modules` |
| `npm run dev` | Starts the frontend and updates the page when you save a file |
| `npm run lint` | Checks the code for likely mistakes |
| `npm run build` | Checks the types and builds the finished files into `dist` |

## Settings
| Setting | File | Value |
| --- | --- | --- |
| Address of the API | `.env` | `http://localhost:5074` |
| Port of the frontend | `vite.config.ts` | `3000` |
| Colours and page width | top of `src/index.css` | |


## Folder structure
| File or folder in `src` | Contains |
| --- | --- |
| `App.tsx` | The top bar, and which address shows which page |
| `api.ts` | All calls to the API, and the error messages |
| `auth.ts` | Saves and reads the login token and the links from the login |
| `types.ts` | What a car, a link and a page of cars look like |
| `index.css` | The styling for all pages |
| `pages` | The login page, the car list and the wishlist |
| `components` | The table, the page buttons and the car form |
| `hooks` | Fetches a page of cars, used by the car list and the wishlist |
