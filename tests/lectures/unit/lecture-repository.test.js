import { afterEach, describe, expect, it, vi } from 'vitest';
import { createLectureRepository } from '../../../lecture-repository.js';

const stored = { id: 'l1', name: 'Uvod u UML', courseId: 'pi' };

function makeStore(items = []) {
  return { read: vi.fn(() => items), write: vi.fn() };
}

describe('createLectureRepository', () => {
  afterEach(() => {
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
  });

  it('lists only lectures that have an id and a name', () => {
    const store = makeStore([stored, null, { id: 'l2' }, { name: 'Bez id-a', courseId: 'pi' }]);

    expect(createLectureRepository(store).list()).toEqual([stored]);
  });

  it('adds a lecture as { id, name, courseId }, keeps existing ones and returns the new one', () => {
    const store = makeStore([stored]);
    const createId = vi.fn(() => 'l2');

    const added = createLectureRepository(store, createId).add({ name: 'Dijagram klasa', courseId: 'pi', extra: 1 });

    expect(added).toEqual({ id: 'l2', name: 'Dijagram klasa', courseId: 'pi' });
    expect(Object.keys(added)).toEqual(['id', 'name', 'courseId']);
    expect(store.write).toHaveBeenCalledWith([stored, added]);
    expect(createId).toHaveBeenCalledOnce();
  });

  it('drops invalid stored records when writing', () => {
    const store = makeStore([null, stored, { id: 'bez-naziva' }]);

    const added = createLectureRepository(store, () => 'l2').add({ name: 'Novo', courseId: 'pi' });

    expect(store.write).toHaveBeenCalledWith([stored, added]);
  });

  it('lets a store write error reach the caller', () => {
    const store = makeStore();
    store.write.mockImplementation(() => {
      throw new Error('QuotaExceededError');
    });

    expect(() => createLectureRepository(store, () => 'l1').add({ name: 'Uvod', courseId: 'pi' }))
      .toThrow('QuotaExceededError');
  });

  it('uses crypto.randomUUID for the id by default', () => {
    const randomUUID = vi.spyOn(window.crypto, 'randomUUID').mockReturnValue('uuid-1');
    const store = makeStore();

    const added = createLectureRepository(store).add({ name: 'Uvod', courseId: 'pi' });

    expect(added.id).toBe('uuid-1');
    expect(randomUUID).toHaveBeenCalledOnce();
  });

  it('builds the id from time and a random number when randomUUID is not available', () => {
    vi.stubGlobal('crypto', {});
    vi.spyOn(Date, 'now').mockReturnValue(1234);
    vi.spyOn(Math, 'random').mockReturnValue(0.5);

    const added = createLectureRepository(makeStore()).add({ name: 'Uvod', courseId: 'pi' });

    expect(added.id).toBe('lecture-1234-8');
  });

  it('uses the fallback id when window.crypto does not exist', () => {
    vi.stubGlobal('crypto', undefined);

    const added = createLectureRepository(makeStore()).add({ name: 'Uvod', courseId: 'pi' });

    expect(added.id).toMatch(/^lecture-\d+-[0-9a-f]*$/);
  });
});
