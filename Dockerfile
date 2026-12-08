FROM nginx:alpine
COPY index.html app.js styles.css courses.html courses.js courses.css lectures.html lectures.js lectures.css lecture-controller.js lecture-course-catalog.js lecture-form-view.js lecture-list-view.js lecture-repository.js lecture-storage.js lecture-validation.js /usr/share/nginx/html/
EXPOSE 80
