// Tijek rada stranice predavanja. Sve ovisnosti dolaze izvana (vidi lectures.js),
// a od svake se koristi samo nekoliko metoda:
//   courses    { list() }
//   lectures   { list(), add(draft) }
//   validator  { firstError(draft, context) }
//   form       { setCoursesAvailable, showCourses, showError, showSuccess, reset, onSubmit }
//   list       { show(entries) }

function describeLectures(lectures, courses) {
  const courseNames = new Map(courses.map((course) => [course.id, course.name]));
  return lectures.map((lecture) => ({
    name: lecture.name,
    courseName: courseNames.get(lecture.courseId) ?? null,
  }));
}

export function createLectureController({ courses, lectures, validator, form, list }) {
  function render() {
    const availableCourses = courses.list();

    form.setCoursesAvailable(availableCourses.length > 0);
    form.showCourses(availableCourses);
    list.show(describeLectures(lectures.list(), availableCourses));
  }

  function handleSubmit(draft) {
    const availableCourses = courses.list();
    if (availableCourses.length === 0) {
      render();
      return;
    }

    const error = validator.firstError(draft, { courses: availableCourses });
    if (error) {
      form.showError(error);
      return;
    }

    try {
      lectures.add(draft);
    } catch {
      form.showError('Predavanje se nije moglo spremiti u ovom pregledniku.');
      return;
    }

    form.reset();
    form.showSuccess('Predavanje je spremljeno i povezano s predmetom.');
    render();
  }

  return {
    start() {
      form.onSubmit(handleSubmit);
      render();
    },
  };
}
