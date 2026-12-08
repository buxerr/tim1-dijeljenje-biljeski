// Dogovoreni ključevi i strukture (usklađeno s KAN-12):
// biljeske.courses:  [{ id, name }]
// biljeske.lectures: [{ id, name, courseId }]
const COURSES_KEY = 'biljeske.courses';
const LECTURES_KEY = 'biljeske.lectures';

function readList(storage, key) {
  try {
    const value = JSON.parse(storage.getItem(key) || '[]');
    return Array.isArray(value) ? value : [];
  } catch {
    return [];
  }
}

// Predmeti: čitanje i spremanje. Ovisi samo o objektu s getItem/setItem
// (localStorage ili bilo koji drugi spremnik istog ugovora) i o generatoru id-a.
export function createCourseRepository(storage, idGenerator) {
  return {
    list() {
      return readList(storage, COURSES_KEY);
    },

    add(name) {
      const course = { id: idGenerator.next(), name };
      const courses = readList(storage, COURSES_KEY);
      courses.push(course);
      storage.setItem(COURSES_KEY, JSON.stringify(courses));
      return course;
    },
  };
}

// Predavanja: modul predmeta ih samo čita, pa dobiva samo jednu metodu.
// Spremanje predavanja ostaje u Leonovom modulu (KAN-12).
export function createLectureReader(storage) {
  return {
    listByCourse(courseId) {
      return readList(storage, LECTURES_KEY).filter((lecture) => lecture.courseId === courseId);
    },
  };
}
