import { describe, expect, it, vi } from 'vitest';
import { createCourseCatalog } from '../../../lecture-course-catalog.js';

describe('createCourseCatalog', () => {
  it('lists only courses that have an id and a name', () => {
    const pi = { id: 'pi', name: 'Programsko inženjerstvo' };
    const store = {
      read: vi.fn(() => [pi, null, { id: 'bez-naziva' }, { name: 'Bez id-a' }, { id: '', name: 'Prazan id' }]),
    };

    expect(createCourseCatalog(store).list()).toEqual([pi]);
    expect(store.read).toHaveBeenCalledOnce();
  });

  it('returns an empty list when the store is empty', () => {
    expect(createCourseCatalog({ read: vi.fn(() => []) }).list()).toEqual([]);
  });

  it('only reads courses: it has no add or remove', () => {
    const catalog = createCourseCatalog({ read: vi.fn(() => []) });

    expect(Object.keys(catalog)).toEqual(['list']);
  });
});
