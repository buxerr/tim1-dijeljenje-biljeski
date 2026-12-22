import { describe, expect, it, vi } from 'vitest';
import { createLectureController } from '../../../lecture-controller.js';

const pi = { id: 'pi', name: 'Programsko inženjerstvo' };
const bp = { id: 'bp', name: 'Baze podataka' };
const uml = { id: 'l1', name: 'Uvod u UML', courseId: 'pi' };
const orphan = { id: 'l2', name: 'Predavanje bez predmeta', courseId: 'obrisan' };

// Kontroler se testira izolirano: katalog predmeta, repozitorij predavanja,
// validator, obrazac i popis zamijenjeni su objektima s vi.fn() metodama.
function makeController({ courseList = [pi, bp], lectureList = [uml], error = null, addError = null } = {}) {
  const handlers = {};
  const courses = { list: vi.fn(() => courseList) };
  const lectures = {
    list: vi.fn(() => lectureList),
    add: vi.fn(() => {
      if (addError) throw addError;
    }),
  };
  const validator = { firstError: vi.fn(() => error) };
  const form = {
    setCoursesAvailable: vi.fn(),
    showCourses: vi.fn(),
    showError: vi.fn(),
    showSuccess: vi.fn(),
    reset: vi.fn(),
    onSubmit: vi.fn((handler) => { handlers.submit = handler; }),
  };
  const list = { show: vi.fn() };
  const controller = createLectureController({ courses, lectures, validator, form, list });
  return { controller, handlers, courses, lectures, validator, form, list };
}

describe('createLectureController', () => {
  it('does nothing until start is called', () => {
    const { form, list, courses } = makeController();

    expect(form.onSubmit).not.toHaveBeenCalled();
    expect(list.show).not.toHaveBeenCalled();
    expect(courses.list).not.toHaveBeenCalled();
  });

  it('on start registers the submit handler and shows courses and lectures with course names', () => {
    const { controller, form, list } = makeController({ lectureList: [uml, orphan] });

    controller.start();

    expect(form.onSubmit).toHaveBeenCalledWith(expect.any(Function));
    expect(form.setCoursesAvailable).toHaveBeenCalledWith(true);
    expect(form.showCourses).toHaveBeenCalledWith([pi, bp]);
    expect(list.show).toHaveBeenCalledWith([
      { name: 'Uvod u UML', courseName: 'Programsko inženjerstvo' },
      { name: 'Predavanje bez predmeta', courseName: null },
    ]);
  });

  it('marks the form as unavailable when there are no courses', () => {
    const { controller, form, list } = makeController({ courseList: [], lectureList: [uml] });

    controller.start();

    expect(form.setCoursesAvailable).toHaveBeenCalledWith(false);
    expect(form.showCourses).toHaveBeenCalledWith([]);
    expect(list.show).toHaveBeenCalledWith([{ name: 'Uvod u UML', courseName: null }]);
  });

  it('saves a valid draft, resets the form, shows success and renders again', () => {
    const { controller, handlers, lectures, validator, form, list } = makeController();
    controller.start();
    list.show.mockClear();
    const draft = { name: 'Dijagram klasa', courseId: 'pi' };

    handlers.submit(draft);

    expect(validator.firstError).toHaveBeenCalledWith(draft, { courses: [pi, bp] });
    expect(lectures.add).toHaveBeenCalledWith(draft);
    expect(form.reset).toHaveBeenCalledOnce();
    expect(form.showSuccess).toHaveBeenCalledWith('Predavanje je spremljeno i povezano s predmetom.');
    expect(form.showError).not.toHaveBeenCalled();
    expect(list.show).toHaveBeenCalledOnce();
    expect(form.reset.mock.invocationCallOrder[0]).toBeLessThan(form.showSuccess.mock.invocationCallOrder[0]);
  });

  it('shows the validation error and does not save', () => {
    const { controller, handlers, lectures, form } = makeController({ error: 'Unesi naziv predavanja.' });
    controller.start();

    handlers.submit({ name: '', courseId: 'pi' });

    expect(form.showError).toHaveBeenCalledWith('Unesi naziv predavanja.');
    expect(lectures.add).not.toHaveBeenCalled();
    expect(form.reset).not.toHaveBeenCalled();
    expect(form.showSuccess).not.toHaveBeenCalled();
  });

  it('shows a storage error and keeps the form when saving fails', () => {
    const { controller, handlers, form, list } = makeController({ addError: new Error('QuotaExceededError') });
    controller.start();
    list.show.mockClear();

    handlers.submit({ name: 'Dijagram klasa', courseId: 'pi' });

    expect(form.showError).toHaveBeenCalledWith('Predavanje se nije moglo spremiti u ovom pregledniku.');
    expect(form.reset).not.toHaveBeenCalled();
    expect(form.showSuccess).not.toHaveBeenCalled();
    expect(list.show).not.toHaveBeenCalled();
  });

  it('only renders again when the courses disappeared before submitting', () => {
    const { controller, handlers, courses, validator, lectures, form } = makeController();
    controller.start();
    courses.list.mockReturnValue([]);
    form.setCoursesAvailable.mockClear();

    handlers.submit({ name: 'Dijagram klasa', courseId: 'pi' });

    expect(validator.firstError).not.toHaveBeenCalled();
    expect(lectures.add).not.toHaveBeenCalled();
    expect(form.showError).not.toHaveBeenCalled();
    expect(form.setCoursesAvailable).toHaveBeenCalledWith(false);
  });
});
