import { describe, expect, it, vi } from 'vitest';
import { createCoursesController } from '../../../courses-controller.js';

const pi = { id: 'pi', name: 'Programsko inženjerstvo' };
const bp = { id: 'bp', name: 'Baze podataka' };
const piLectures = [{ id: 'l1', name: 'Uvod u Scrum', courseId: 'pi' }];

// Kontroler se testira izolirano: prikaz, repozitorij predmeta, čitač predavanja
// i validator zamijenjeni su funkcijama vi.fn().
function makeController({ storedCourses = [pi, bp], errors = [], addError = null } = {}) {
  const handlers = {};
  const view = {
    onSubmit: vi.fn((handler) => { handlers.submit = handler; }),
    showMessage: vi.fn(),
    resetForm: vi.fn(),
    showCourses: vi.fn(),
    showLectures: vi.fn(),
  };
  const courses = {
    list: vi.fn(() => storedCourses),
    add: vi.fn(() => {
      if (addError) throw addError;
    }),
  };
  const lectures = { listByCourse: vi.fn(() => piLectures) };
  const validator = { validate: vi.fn(() => errors) };
  const controller = createCoursesController({ view, courses, lectures, validator });
  return { controller, handlers, view, courses, lectures, validator };
}

function lastOnSelect(view) {
  return view.showCourses.mock.calls.at(-1)[2];
}

describe('createCoursesController', () => {
  it('registers the submit handler when created', () => {
    const { view } = makeController();

    expect(view.onSubmit).toHaveBeenCalledOnce();
    expect(view.onSubmit).toHaveBeenCalledWith(expect.any(Function));
  });

  it('shows all courses without a selection and hides lectures on initialize', () => {
    const { controller, view, lectures } = makeController();

    controller.initialize();

    expect(view.showCourses).toHaveBeenCalledWith([pi, bp], null, expect.any(Function));
    expect(view.showLectures).toHaveBeenCalledWith(undefined, []);
    expect(lectures.listByCourse).not.toHaveBeenCalled();
  });

  it('shows the lectures of a selected course and marks it as selected', () => {
    const { controller, view, lectures } = makeController();
    controller.initialize();

    lastOnSelect(view)('pi');

    expect(view.showCourses).toHaveBeenLastCalledWith([pi, bp], 'pi', expect.any(Function));
    expect(lectures.listByCourse).toHaveBeenCalledWith('pi');
    expect(view.showLectures).toHaveBeenLastCalledWith(pi, piLectures);
  });

  it('hides lectures when the selected id is not among the stored courses', () => {
    const { controller, view, lectures } = makeController();
    controller.initialize();

    lastOnSelect(view)('deleted');

    expect(view.showLectures).toHaveBeenLastCalledWith(undefined, []);
    expect(lectures.listByCourse).not.toHaveBeenCalled();
  });

  it('shows the first validation error and does not save an invalid name', () => {
    const { handlers, view, courses, validator } = makeController({ errors: ['Unesi naziv predmeta.', 'Drugo.'] });

    handlers.submit('');

    expect(validator.validate).toHaveBeenCalledWith('');
    expect(view.showMessage).toHaveBeenCalledWith('Unesi naziv predmeta.');
    expect(courses.add).not.toHaveBeenCalled();
    expect(view.resetForm).not.toHaveBeenCalled();
  });

  it('saves a valid name, clears the form and refreshes the list', () => {
    const { handlers, view, courses } = makeController();

    handlers.submit('Baze podataka');

    expect(courses.add).toHaveBeenCalledWith('Baze podataka');
    expect(view.resetForm).toHaveBeenCalledOnce();
    expect(courses.list).toHaveBeenCalled();
    expect(view.showCourses).toHaveBeenCalledWith([pi, bp], null, expect.any(Function));
    expect(view.showMessage).not.toHaveBeenCalled();
  });

  it('keeps the selected course after a new course is saved', () => {
    const { controller, handlers, view } = makeController();
    controller.initialize();
    lastOnSelect(view)('pi');

    handlers.submit('Fizika');

    expect(view.showCourses).toHaveBeenLastCalledWith([pi, bp], 'pi', expect.any(Function));
    expect(view.showLectures).toHaveBeenLastCalledWith(pi, piLectures);
  });

  it('shows a message and keeps the form when saving fails', () => {
    const { handlers, view } = makeController({ addError: new Error('QuotaExceededError') });

    handlers.submit('Baze podataka');

    expect(view.showMessage).toHaveBeenCalledWith('Predmet se nije mogao spremiti u ovom pregledniku.');
    expect(view.resetForm).not.toHaveBeenCalled();
    expect(view.showCourses).not.toHaveBeenCalled();
  });
});
