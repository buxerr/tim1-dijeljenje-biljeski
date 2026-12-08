// Tijek rada stranice predmeta. Sve ovisnosti dobiva izvana i
// ne zna ništa o DOM-u ni localStorageu.
export function createCoursesController({ view, courses, lectures, validator }) {
  let selectedCourseId = null;

  function refresh() {
    const allCourses = courses.list();
    const selected = allCourses.find((course) => course.id === selectedCourseId);

    view.showCourses(allCourses, selectedCourseId, select);
    view.showLectures(selected, selected ? lectures.listByCourse(selected.id) : []);
  }

  function select(courseId) {
    selectedCourseId = courseId;
    refresh();
  }

  // KAN-11: stvaranje i spremanje predmeta
  function create(name) {
    const errors = validator.validate(name);

    if (errors.length > 0) {
      view.showMessage(errors[0]);
      return;
    }

    try {
      courses.add(name);
      view.resetForm();
      refresh();
    } catch {
      view.showMessage('Predmet se nije mogao spremiti u ovom pregledniku.');
    }
  }

  view.onSubmit(create);

  return {
    initialize: refresh,
  };
}
