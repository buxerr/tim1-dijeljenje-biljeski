import { describe, expect, it, vi } from 'vitest';
import {
  createLectureValidator,
  DEFAULT_LECTURE_RULES,
  requireExistingCourse,
  requireLectureName,
} from '../../../lecture-validation.js';

const courses = [{ id: 'pi', name: 'Programsko inženjerstvo' }];

describe('requireLectureName', () => {
  it('returns a message when the name is empty', () => {
    expect(requireLectureName({ name: '', courseId: 'pi' })).toBe('Unesi naziv predavanja.');
  });

  it('accepts a non-empty name', () => {
    expect(requireLectureName({ name: 'Uvod u UML', courseId: 'pi' })).toBeNull();
  });
});

describe('requireExistingCourse', () => {
  it('accepts a course that exists', () => {
    expect(requireExistingCourse({ name: 'Uvod', courseId: 'pi' }, { courses })).toBeNull();
  });

  it.each([[''], ['nepostojeci']])('rejects course id "%s" that is not in the list', (courseId) => {
    expect(requireExistingCourse({ name: 'Uvod', courseId }, { courses }))
      .toBe('Odaberi predmet kojem predavanje pripada.');
  });
});

describe('createLectureValidator', () => {
  it('uses name and course rules by default, in that order', () => {
    expect(DEFAULT_LECTURE_RULES).toEqual([requireLectureName, requireExistingCourse]);

    const validator = createLectureValidator();

    expect(validator.firstError({ name: '', courseId: '' }, { courses })).toBe('Unesi naziv predavanja.');
    expect(validator.firstError({ name: 'Uvod', courseId: '' }, { courses }))
      .toBe('Odaberi predmet kojem predavanje pripada.');
    expect(validator.firstError({ name: 'Uvod', courseId: 'pi' }, { courses })).toBeNull();
  });

  it('stops at the first rule that returns a message and passes draft and context to rules', () => {
    const draft = { name: 'x', courseId: 'pi' };
    const context = { courses };
    const passing = vi.fn(() => null);
    const failing = vi.fn(() => 'Prva greška');
    const notReached = vi.fn(() => 'Druga greška');

    const error = createLectureValidator([passing, failing, notReached]).firstError(draft, context);

    expect(error).toBe('Prva greška');
    expect(passing).toHaveBeenCalledWith(draft, context);
    expect(failing).toHaveBeenCalledWith(draft, context);
    expect(notReached).not.toHaveBeenCalled();
  });

  it('returns null when there are no rules', () => {
    expect(createLectureValidator([]).firstError({}, {})).toBeNull();
  });
});
