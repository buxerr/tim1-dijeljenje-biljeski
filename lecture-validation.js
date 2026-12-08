// Pravilo provjere: (draft, context) => poruka greške ili null.
//   draft   { name, courseId } iz obrasca
//   context { courses } – predmeti koji trenutačno postoje
// Pravila se provjeravaju redom; prikazuje se prva greška.

export function requireLectureName(draft) {
  return draft.name ? null : 'Unesi naziv predavanja.';
}

export function requireExistingCourse(draft, { courses }) {
  return courses.some((course) => course.id === draft.courseId)
    ? null
    : 'Odaberi predmet kojem predavanje pripada.';
}

export const DEFAULT_LECTURE_RULES = [requireLectureName, requireExistingCourse];

export function createLectureValidator(rules = DEFAULT_LECTURE_RULES) {
  return {
    firstError(draft, context) {
      for (const rule of rules) {
        const error = rule(draft, context);
        if (error) return error;
      }
      return null;
    },
  };
}
