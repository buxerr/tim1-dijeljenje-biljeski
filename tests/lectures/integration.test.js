import { readFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { beforeEach, describe, expect, it, vi } from 'vitest';

// Integracijski test stranice Predavanja: učitava stvarni lectures.js, koji povezuje
// stvarni kontroler, katalog predmeta, repozitorij, spremnik, validator i prikaze
// s DOM-om iz lectures.html i localStorageom jsdom okruženja. Nema mockova.
//
// Ovo NIJE end-to-end UI/API test: stranica Predavanja zasad sprema podatke samo
// u localStorage i ne poziva backend. Backend HTTP rute testiraju se zasebno u
// backend/Notes.Api.Tests/LecturesApiTests.cs.
const root = resolve(import.meta.dirname, '../..');
const bodyOf = async (file) => (await readFile(resolve(root, file), 'utf8')).match(/<body>([\s\S]*)<\/body>/)[1];
const lecturesBody = await bodyOf('lectures.html');
const coursesBody = await bodyOf('courses.html');

const $ = (selector) => document.querySelector(selector);
const $$ = (selector) => [...document.querySelectorAll(selector)];
const storedLectures = () => JSON.parse(localStorage.getItem('biljeske.lectures'));
const shownLectures = () => $$('#lecture-list li').map((item) => [
  item.querySelector('strong').textContent,
  item.querySelector('span').textContent,
]);

async function openLecturesPage() {
  document.body.innerHTML = lecturesBody;
  vi.resetModules();
  await import('../../lectures.js');
}

async function openCoursesPage() {
  document.body.innerHTML = coursesBody;
  vi.resetModules();
  await import('../../courses.js');
}

function submitLecture(name, courseId) {
  $('#lecture-name').value = name;
  $('#course-select').value = courseId;
  $('#lecture-form').dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
}

describe('lectures page with real modules, DOM and localStorage', () => {
  beforeEach(() => {
    localStorage.clear();
  });

  it('without courses hides the form and explains that a course is needed first', async () => {
    await openLecturesPage();

    expect($('#lecture-form').hidden).toBe(true);
    expect($('#no-courses').hidden).toBe(false);
    expect($('#no-lectures').hidden).toBe(false);
    expect(shownLectures()).toEqual([]);
  });

  it('validates, saves lectures linked to a course, shows them and keeps them after reload', async () => {
    localStorage.setItem('biljeske.courses', JSON.stringify([
      { id: 'pi', name: 'Programsko inženjerstvo' },
      { id: 'bp', name: 'Baze podataka' },
      { id: '', name: 'Neispravan zapis' },
    ]));

    await openLecturesPage();
    expect($('#lecture-form').hidden).toBe(false);
    expect($('#no-courses').hidden).toBe(true);
    expect([...$('#course-select').options].map((option) => option.textContent))
      .toEqual(['Odaberi predmet', 'Programsko inženjerstvo', 'Baze podataka']);

    submitLecture('   ', 'pi');
    expect($('#form-message').textContent).toBe('Unesi naziv predavanja.');
    expect(localStorage.getItem('biljeske.lectures')).toBeNull();

    submitLecture('Uvod u UML', '');
    expect($('#form-message').textContent).toBe('Odaberi predmet kojem predavanje pripada.');
    expect($('#lecture-name').value).toBe('Uvod u UML');
    expect(localStorage.getItem('biljeske.lectures')).toBeNull();

    submitLecture('  Uvod u UML ', 'pi');
    expect($('#form-message').textContent).toBe('Predavanje je spremljeno i povezano s predmetom.');
    expect($('#form-message').classList.contains('is-success')).toBe(true);
    expect($('#lecture-name').value).toBe('');
    expect($('#course-select').value).toBe('');

    submitLecture('Relacijski model', 'bp');

    expect(shownLectures()).toEqual([
      ['Uvod u UML', 'Programsko inženjerstvo'],
      ['Relacijski model', 'Baze podataka'],
    ]);
    expect($('#no-lectures').hidden).toBe(true);

    const stored = storedLectures();
    expect(stored.map(({ name, courseId }) => ({ name, courseId }))).toEqual([
      { name: 'Uvod u UML', courseId: 'pi' },
      { name: 'Relacijski model', courseId: 'bp' },
    ]);
    stored.forEach((lecture) => {
      expect(Object.keys(lecture)).toEqual(['id', 'name', 'courseId']);
      expect(lecture.id).toEqual(expect.any(String));
    });
    expect(new Set(stored.map(({ id }) => id)).size).toBe(2);

    // Ponovno učitavanje stranice čita isti localStorage.
    await openLecturesPage();
    expect(shownLectures()).toEqual([
      ['Uvod u UML', 'Programsko inženjerstvo'],
      ['Relacijski model', 'Baze podataka'],
    ]);
  });

  it('shows a notice for a lecture whose course no longer exists and ignores broken storage', async () => {
    localStorage.setItem('biljeske.courses', JSON.stringify([{ id: 'pi', name: 'Programsko inženjerstvo' }]));
    localStorage.setItem('biljeske.lectures', JSON.stringify([
      { id: 'l1', name: 'Uvod u UML', courseId: 'pi' },
      { id: 'l2', name: 'Stari sadržaj', courseId: 'obrisan-predmet' },
      { id: 'l3' },
    ]));

    await openLecturesPage();
    expect(shownLectures()).toEqual([
      ['Uvod u UML', 'Programsko inženjerstvo'],
      ['Stari sadržaj', 'Predmet nije pronađen'],
    ]);

    localStorage.setItem('biljeske.lectures', '{oštećeno');
    await openLecturesPage();
    expect(shownLectures()).toEqual([]);
    expect($('#no-lectures').hidden).toBe(false);
  });

  it('a course created on the courses page gets a lecture that the courses page then shows', async () => {
    await openCoursesPage();
    $('#course-name').value = 'Programsko inženjerstvo';
    $('#course-form').dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    const [course] = JSON.parse(localStorage.getItem('biljeske.courses'));

    await openLecturesPage();
    submitLecture('Uvod u UML', course.id);
    expect(storedLectures()[0].courseId).toBe(course.id);

    await openCoursesPage();
    $$('.course-button').find((button) => button.textContent === 'Programsko inženjerstvo').click();
    expect($$('#lectures-list li').map((item) => item.textContent)).toEqual(['Uvod u UML']);
  });
});
