// Obrazac za novo predavanje: čita unos, prikazuje predmete i poruke. Ne zna ništa o pohrani.
export function createLectureFormView(root = document) {
  const form = root.querySelector('#lecture-form');
  const nameInput = root.querySelector('#lecture-name');
  const courseSelect = root.querySelector('#course-select');
  const message = root.querySelector('#form-message');
  const noCoursesNote = root.querySelector('#no-courses');
  const placeholder = courseSelect.options[0];

  function showMessage(text, isSuccess) {
    message.textContent = text;
    message.classList.toggle('is-success', isSuccess);
  }

  function readDraft() {
    return { name: nameInput.value.trim(), courseId: courseSelect.value };
  }

  return {
    setCoursesAvailable(hasCourses) {
      noCoursesNote.hidden = hasCourses;
      form.hidden = !hasCourses;
    },

    showCourses(courses) {
      const selected = courseSelect.value;
      const options = courses.map((course) => {
        const option = document.createElement('option');
        option.value = course.id;
        option.textContent = course.name;
        return option;
      });

      courseSelect.replaceChildren(placeholder, ...options);
      courseSelect.value = courses.some((course) => course.id === selected) ? selected : '';
    },

    showError(text) {
      showMessage(text, false);
    },

    showSuccess(text) {
      showMessage(text, true);
    },

    reset() {
      form.reset();
    },

    onSubmit(handler) {
      form.addEventListener('submit', (event) => {
        event.preventDefault();
        handler(readDraft());
      });
    },
  };
}
