import { describe, expect, it, vi } from 'vitest';
import { createCourseRepository, createLectureReader } from '../../../course-repository.js';

function makeStorage(initial = {}) {
  const values = { ...initial };
  return {
    getItem: vi.fn((key) => (key in values ? values[key] : null)),
    setItem: vi.fn((key, value) => { values[key] = value; }),
  };
}

describe('createCourseRepository', () => {
  it('returns an empty list when nothing is stored', () => {
    const storage = makeStorage();

    expect(createCourseRepository(storage, { next: vi.fn() }).list()).toEqual([]);
    expect(storage.getItem).toHaveBeenCalledWith('biljeske.courses');
  });

  it('returns the stored courses', () => {
    const courses = [{ id: 'a', name: 'Baze podataka' }];
    const storage = makeStorage({ 'biljeske.courses': JSON.stringify(courses) });

    expect(createCourseRepository(storage, { next: vi.fn() }).list()).toEqual(courses);
  });

  it.each([
    ['invalid JSON', '{not json'],
    ['a JSON object instead of a list', '{"id":"a"}'],
    ['an empty string', ''],
  ])('returns an empty list for %s', (_label, stored) => {
    const storage = makeStorage({ 'biljeske.courses': stored });

    expect(createCourseRepository(storage, { next: vi.fn() }).list()).toEqual([]);
  });

  it('adds a course with an id from the generator and keeps existing courses', () => {
    const existing = { id: 'old', name: 'Baze podataka' };
    const storage = makeStorage({ 'biljeske.courses': JSON.stringify([existing]) });
    const idGenerator = { next: vi.fn(() => 'new-id') };

    const created = createCourseRepository(storage, idGenerator).add('Programsko inženjerstvo');

    expect(created).toEqual({ id: 'new-id', name: 'Programsko inženjerstvo' });
    expect(idGenerator.next).toHaveBeenCalledOnce();
    expect(storage.setItem).toHaveBeenCalledWith(
      'biljeske.courses',
      JSON.stringify([existing, { id: 'new-id', name: 'Programsko inženjerstvo' }]),
    );
  });

  it('stores only the agreed { id, name } shape', () => {
    const storage = makeStorage();

    createCourseRepository(storage, { next: () => 'x' }).add('PI');

    expect(Object.keys(JSON.parse(storage.setItem.mock.calls[0][1])[0])).toEqual(['id', 'name']);
  });

  it('replaces corrupt stored data with a list containing the new course', () => {
    const storage = makeStorage({ 'biljeske.courses': '{broken' });

    createCourseRepository(storage, { next: () => 'x' }).add('PI');

    expect(JSON.parse(storage.setItem.mock.calls[0][1])).toEqual([{ id: 'x', name: 'PI' }]);
  });

  it('lets a storage error reach the caller', () => {
    const storage = makeStorage();
    storage.setItem.mockImplementation(() => { throw new Error('QuotaExceededError'); });

    expect(() => createCourseRepository(storage, { next: () => 'x' }).add('PI')).toThrow('QuotaExceededError');
  });
});

describe('createLectureReader', () => {
  const lectures = [
    { id: 'l1', name: 'Uvod u Scrum', courseId: 'pi' },
    { id: 'l2', name: 'Normalizacija', courseId: 'bp' },
    { id: 'l3', name: 'UML dijagrami', courseId: 'pi' },
  ];

  it('returns only the lectures that belong to the course id', () => {
    const storage = makeStorage({ 'biljeske.lectures': JSON.stringify(lectures) });

    expect(createLectureReader(storage).listByCourse('pi')).toEqual([lectures[0], lectures[2]]);
    expect(storage.getItem).toHaveBeenCalledWith('biljeske.lectures');
  });

  it('compares course ids strictly instead of by name', () => {
    const storage = makeStorage({ 'biljeske.lectures': JSON.stringify([{ id: 'l', name: 'X', courseId: 1 }]) });

    expect(createLectureReader(storage).listByCourse('1')).toEqual([]);
  });

  it('returns an empty list when no lectures are stored or the data is corrupt', () => {
    expect(createLectureReader(makeStorage()).listByCourse('pi')).toEqual([]);
    expect(createLectureReader(makeStorage({ 'biljeske.lectures': 'nope' })).listByCourse('pi')).toEqual([]);
  });

  it('exposes only listByCourse to the courses page', () => {
    expect(Object.keys(createLectureReader(makeStorage()))).toEqual(['listByCourse']);
  });
});
