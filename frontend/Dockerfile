# SDS web – Vite ile derlenir, nginx ile sunulur; /api istekleri api servisine aktarılır. Bağlam: frontend/
FROM node:22-alpine AS derleme
WORKDIR /src
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npm run build

FROM nginx:1.27-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=derleme /src/dist /usr/share/nginx/html
EXPOSE 80
