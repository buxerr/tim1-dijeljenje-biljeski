// Dogovoreni oblik zapisa (usklađeno s courses.js): { id, name, courseId }
function isValidLecture(lecture) {
  return Boolean(lecture && lecture.id && lecture.name);
}

function createLectureId() {
  if (window.crypto?.randomUUID) return window.crypto.randomUUID();
  return `lecture-${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

export function createLectureRepository(store, createId = createLectureId) {
  function list() {
    return store.read().filter(isValidLecture);
  }

  return {
    list,

    add({ name, courseId }) {
      const lecture = { id: createId(), name, courseId };
      store.write([...list(), lecture]);
      return lecture;
    },
  };
}
