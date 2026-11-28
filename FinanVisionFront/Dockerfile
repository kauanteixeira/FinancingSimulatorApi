# Etapa 1: build do front (Node só existe durante o build)
FROM node:22-alpine AS build
WORKDIR /app

# Copia só os arquivos de dependências antes: o npm ci fica em cache enquanto elas não mudam
COPY package.json package-lock.json ./
RUN npm ci

COPY . ./
# O Vite grava as variáveis VITE_* no código na hora do build.
# Vazio = URLs relativas (mesma origem): o Nginx encaminha /api/ para a API.
ARG VITE_API_BASE_URL=""
ENV VITE_API_BASE_URL=$VITE_API_BASE_URL
RUN npm run build

# Etapa 2: Nginx serve os arquivos estáticos e faz o proxy da API
FROM nginx:stable-alpine AS final
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
