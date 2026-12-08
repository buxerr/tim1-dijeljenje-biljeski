FROM nginx:alpine
COPY *.html *.js *.css /usr/share/nginx/html/
EXPOSE 80
