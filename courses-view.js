// Prikaz stranice predmeta: samo čitanje forme i crtanje DOM-a, bez pravila i pohrane.
export function createCoursesView(documentRef = document) {
  const form = documentRef.querySelector('#course-form');
  const message = documentRef.querySelector('#course-message');
  const list = documentRef.querySelector('#courses-list');
  const emptyNote = documentRef.querySelector('#courses-empty');
  const lecturesPanel = documentRef.querySelector('#lectures-panel');
  const lecturesTitle = documentRef.querySelector('#lectures-title');
  const lecturesList = documentRef.querySelector('#lectures-list');
  const lecturesEmpty = documentRef.querySelector('#lectures-empty');

  return {
    onSubmit(handler) {
      form.addEventListener('submit', (event) => {
        event.preventDefault();
        handler(form.elements.courseName.value.trim());
      });
    },

    showMessage(text) {
      message.textContent = text;
    },

    resetForm() {
      form.reset();
      message.textContent = '';
    },

    // KAN-13, kriterij 1: prikazan je popis predmeta
    showCourses(courses, selectedCourseId, onSelect) {
      list.replaceChildren();
      emptyNote.hidden = courses.length > 0;

      courses.forEach((course) => {
        const item = documentRef.createElement('li');
        const button = documentRef.createElement('button');
        button.type = 'button';
        button.className = 'course-button';
        button.textContent = course.name;
        button.setAttribute('aria-pressed', String(course.id === selectedCourseId));
        button.addEventListener('click', () => onSelect(course.id));
        item.append(button);
        list.append(item);
      });
    },

    // KAN-13, kriterij 2: za odabrani predmet prikazana su njegova predavanja
    showLectures(course, lectures) {
      lecturesPanel.hidden = !course;
      if (!course) return;

      lecturesTitle.textContent = `Predavanja: ${course.name}`;
      lecturesList.replaceChildren();
      lecturesEmpty.hidden = lectures.length > 0;

      lectures.forEach((lecture) => {
        const item = documentRef.createElement('li');
        item.textContent = lecture.name;
        lecturesList.append(item);
      });
    },
  };
}
