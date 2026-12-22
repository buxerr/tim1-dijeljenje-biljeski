import { describe, expect, it, vi } from 'vitest';
import { createStorageListStore } from '../../../lecture-storage.js';

// Web Storage je zamijenjen objektom s vi.fn() metodama getItem/setItem.
function makeStorage(value = null) {
  return { getItem: vi.fn(() => value), setItem: vi.fn() };
}

describe('createStorageListStore', () => {
  it('reads the array stored under its key', () => {
    const storage = makeStorage('[{"id":"pi","name":"PI"}]');
    const store = createStorageListStore(() => storage, 'biljeske.courses');

    expect(store.read()).toEqual([{ id: 'pi', name: 'PI' }]);
    expect(storage.getItem).toHaveBeenCalledWith('biljeske.courses');
  });

  it.each([
    ['nothing is stored', null],
    ['an empty string is stored', ''],
    ['the value is not JSON', '{oštećeno'],
    ['the value is an object', '{"id":"pi"}'],
    ['the value is a number', '42'],
  ])('returns an empty array when %s', (_, value) => {
    expect(createStorageListStore(() => makeStorage(value), 'k').read()).toEqual([]);
  });

  it('returns an empty array when the storage itself cannot be accessed', () => {
    const getStorage = vi.fn(() => {
      throw new Error('SecurityError');
    });

    expect(createStorageListStore(getStorage, 'k').read()).toEqual([]);
  });

  it('asks for the storage only when reading or writing', () => {
    const storage = makeStorage();
    const getStorage = vi.fn(() => storage);

    const store = createStorageListStore(getStorage, 'k');
    expect(getStorage).not.toHaveBeenCalled();

    store.read();
    store.write([]);
    expect(getStorage).toHaveBeenCalledTimes(2);
  });

  it('writes the whole array as JSON under its key', () => {
    const storage = makeStorage();
    const items = [{ id: 'l1', name: 'Uvod', courseId: 'pi' }];

    createStorageListStore(() => storage, 'biljeske.lectures').write(items);

    expect(storage.setItem).toHaveBeenCalledWith('biljeske.lectures', JSON.stringify(items));
  });

  it('lets a write error reach the caller', () => {
    const storage = makeStorage();
    storage.setItem.mockImplementation(() => {
      throw new Error('QuotaExceededError');
    });

    expect(() => createStorageListStore(() => storage, 'k').write([])).toThrow('QuotaExceededError');
  });

  it('works with the real jsdom localStorage', () => {
    localStorage.clear();
    const store = createStorageListStore(() => window.localStorage, 'biljeske.test');

    store.write([{ id: 'a' }]);

    expect(store.read()).toEqual([{ id: 'a' }]);
    localStorage.clear();
  });
});
