import { describe, expect, it, vi } from 'vitest';

const initialize = vi.fn();
const idGenerator = { next: vi.fn() };
const parts = {
  view: { name: 'courses-view' },
  repository: { name: 'course-repository' },
  lectures: { name: 'lecture-reader' },
  validator: { name: 'course-validator' },
};

vi.mock('../../../courses-controller.js', () => ({
  createCoursesController: vi.fn(() => ({ initialize })),
}));
vi.mock('../../../course-repository.js', () => ({
  createCourseRepository: vi.fn(() => parts.repository),
  createLectureReader: vi.fn(() => parts.lectures),
}));
vi.mock('../../../course-validation.js', () => ({
  createCourseValidator: vi.fn(() => parts.validator),
}));
vi.mock('../../../course-id.js', () => ({
  createDefaultIdGenerator: vi.fn(() => idGenerator),
}));
vi.mock('../../../courses-view.js', () => ({
  createCoursesView: vi.fn(() => parts.view),
}));

const { createCoursesController } = await import('../../../courses-controller.js');
const { createCourseRepository, createLectureReader } = await import('../../../course-repository.js');
const { createCourseValidator } = await import('../../../course-validation.js');
const { createDefaultIdGenerator } = await import('../../../course-id.js');
const { createCoursesView } = await import('../../../courses-view.js');

describe('courses.js entry point', () => {
  it('wires storage, views and validator into the controller and initializes it', async () => {
    await import('../../../courses.js');

    expect(createCoursesView).toHaveBeenCalledWith();
    expect(createDefaultIdGenerator).toHaveBeenCalledOnce();
    expect(createCourseRepository).toHaveBeenCalledWith(window.localStorage, idGenerator);
    expect(createLectureReader).toHaveBeenCalledWith(window.localStorage);
    expect(createCourseValidator).toHaveBeenCalledWith();
    expect(createCoursesController).toHaveBeenCalledWith({
      view: parts.view,
      courses: parts.repository,
      lectures: parts.lectures,
      validator: parts.validator,
    });
    expect(initialize).toHaveBeenCalledOnce();
  });
});
