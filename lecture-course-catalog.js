// Predmeti iz perspektive modula predavanja: samo ih čita.
// Stvaranje predmeta pripada stranici predmeta (courses.js), pa ovdje namjerno nema add ni remove.
function isValidCourse(course) {
  return Boolean(course && course.id && course.name);
}

export function createCourseCatalog(store) {
  return {
    list() {
      return store.read().filter(isValidCourse);
    },
  };
}
