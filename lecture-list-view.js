// Popis spremljenih predavanja. Prima već pripremljene stavke { name, courseName }.
const MISSING_COURSE_TEXT = 'Predmet nije pronađen';

export function createLectureListView(root = document) {
  const list = root.querySelector('#lecture-list');
  const emptyNote = root.querySelector('#no-lectures');

  function createItem({ name, courseName }) {
    const item = document.createElement('li');

    const title = document.createElement('strong');
    title.textContent = name;

    const course = document.createElement('span');
    course.textContent = courseName || MISSING_COURSE_TEXT;

    item.append(title, course);
    return item;
  }

  return {
    show(entries) {
      list.replaceChildren(...entries.map(createItem));
      emptyNote.hidden = entries.length > 0;
    },
  };
}
