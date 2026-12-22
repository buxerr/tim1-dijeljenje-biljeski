import { afterEach, describe, expect, it, vi } from 'vitest';

// Ulazna točka lectures.js testira se izolirano: svi moduli koje povezuje
// zamijenjeni su s vi.fn(), pa test provjerava samo kako se oni spajaju.
const start = vi.fn();
const parts = {
  catalog: { list: vi.fn() },
  repository: { list: vi.fn(), add: vi.fn() },
  validator: { firstError: vi.fn() },
  form: { name: 'form' },
  list: { name: 'list' },
};

vi.mock('../../../lecture-controller.js', () => ({ createLectureController: vi.fn(() => ({ start })) }));
vi.mock('../../../lecture-course-catalog.js', () => ({ createCourseCatalog: vi.fn(() => parts.catalog) }));
vi.mock('../../../lecture-form-view.js', () => ({ createLectureFormView: vi.fn(() => parts.form) }));
vi.mock('../../../lecture-list-view.js', () => ({ createLectureListView: vi.fn(() => parts.list) }));
vi.mock('../../../lecture-repository.js', () => ({ createLectureRepository: vi.fn(() => parts.repository) }));
vi.mock('../../../lecture-validation.js', () => ({ createLectureValidator: vi.fn(() => parts.validator) }));
vi.mock('../../../lecture-storage.js', () => ({
  createStorageListStore: vi.fn((getStorage, key) => ({ getStorage, key })),
}));

const { createLectureController } = await import('../../../lecture-controller.js');
const { createCourseCatalog } = await import('../../../lecture-course-catalog.js');
const { createLectureFormView } = await import('../../../lecture-form-view.js');
const { createLectureListView } = await import('../../../lecture-list-view.js');
const { createLectureRepository } = await import('../../../lecture-repository.js');
const { createStorageListStore } = await import('../../../lecture-storage.js');
const { createLectureValidator } = await import('../../../lecture-validation.js');

describe('lectures.js entry point', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('wires the localStorage stores, views and validator into the controller and starts it', async () => {
    await import('../../../lectures.js');

    expect(createStorageListStore).toHaveBeenCalledTimes(2);
    const [coursesStore, lecturesStore] = createStorageListStore.mock.results.map((result) => result.value);
    expect(coursesStore.key).toBe('biljeske.courses');
    expect(lecturesStore.key).toBe('biljeske.lectures');
    expect(coursesStore.getStorage()).toBe(window.localStorage);
    expect(lecturesStore.getStorage).toBe(coursesStore.getStorage);

    expect(createCourseCatalog).toHaveBeenCalledWith(coursesStore);
    expect(createLectureRepository).toHaveBeenCalledWith(lecturesStore);
    expect(createLectureValidator).toHaveBeenCalledWith();
    expect(createLectureFormView).toHaveBeenCalledWith(document);
    expect(createLectureListView).toHaveBeenCalledWith(document);
    expect(createLectureController).toHaveBeenCalledWith({
      courses: parts.catalog,
      lectures: parts.repository,
      validator: parts.validator,
      form: parts.form,
      list: parts.list,
    });
    expect(start).toHaveBeenCalledOnce();

    // Spremnik dohvaća window.localStorage tek kad se koristi, a ne pri učitavanju stranice.
    const replacement = { getItem: vi.fn(), setItem: vi.fn() };
    vi.stubGlobal('localStorage', replacement);
    expect(coursesStore.getStorage()).toBe(replacement);
  });
});
