import { readFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { beforeEach, describe, expect, it, vi } from 'vitest';

// Integracijski test stranice Predmeti: učitava stvarni courses.js, koji povezuje
// stvarni prikaz, kontroler, repozitorij, validator i generator id-a s DOM-om iz
// courses.html i localStorageom jsdom okruženja. Nema mockova ni backenda:
// stranica Predmeti zasad sprema podatke samo u localStorage.
const html = await readFile(resolve(import.meta.dirname, '../../courses.html'), 'utf8');
const body = html.match(/<body>([\s\S]*)<\/body>/)[1];

const $ = (selector) => document.querySelector(selector);
const $$ = (selector) => [...document.querySelectorAll(selector)];

async function openCoursesPage() {
  document.body.innerHTML = body;
  vi.resetModules();
  await import('../../courses.js');
}

function submitCourse(name) {
  $('#course-name').value = name;
  $('#course-form').dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
}

function clickCourse(name) {
  $$('.course-button').find((button) => button.textContent === name).click();
}

describe('courses page with real modules, DOM and localStorage', () => {
  beforeEach(() => {
    localStorage.clear();
  });

  it('creates courses, keeps them after reload and shows lectures of the selected course', async () => {
    await openCoursesPage();
    expect($('#courses-empty').hidden).toBe(false);
    expect($('#lectures-panel').hidden).toBe(true);

    submitCourse('   ');
    expect($('#course-message').textContent).toBe('Unesi naziv predmeta.');
    expect(localStorage.getItem('biljeske.courses')).toBeNull();

    submitCourse('  Programsko inženjerstvo ');
    submitCourse('Baze podataka');

    expect($('#course-message').textContent).toBe('');
    expect($('#course-name').value).toBe('');
    expect($$('.course-button').map((button) => button.textContent))
      .toEqual(['Programsko inženjerstvo', 'Baze podataka']);

    const stored = JSON.parse(localStorage.getItem('biljeske.courses'));
    expect(stored.map(({ name }) => name)).toEqual(['Programsko inženjerstvo', 'Baze podataka']);
    stored.forEach((course) => {
      expect(Object.keys(course)).toEqual(['id', 'name']);
      expect(course.id).toEqual(expect.any(String));
    });
    expect(new Set(stored.map(({ id }) => id)).size).toBe(2);

    // Predavanje u dogovorenom KAN-12 formatu, kakvo sprema stranica Predavanja.
    localStorage.setItem('biljeske.lectures', JSON.stringify([
      { id: 'l1', name: 'Uvod u Scrum', courseId: stored[0].id },
      { id: 'l2', name: 'Predavanje drugog predmeta', courseId: 'nepostojeci-predmet' },
    ]));

    await openCoursesPage();
    expect($$('.course-button').map((button) => button.textContent))
      .toEqual(['Programsko inženjerstvo', 'Baze podataka']);
    expect($('#lectures-panel').hidden).toBe(true);

    clickCourse('Programsko inženjerstvo');
    expect($('#lectures-panel').hidden).toBe(false);
    expect($('#lectures-title').textContent).toBe('Predavanja: Programsko inženjerstvo');
    expect($$('#lectures-list li').map((item) => item.textContent)).toEqual(['Uvod u Scrum']);
    expect($$('.course-button').map((button) => button.getAttribute('aria-pressed'))).toEqual(['true', 'false']);

    clickCourse('Baze podataka');
    expect($('#lectures-title').textContent).toBe('Predavanja: Baze podataka');
    expect($('#lectures-empty').hidden).toBe(false);
    expect($$('#lectures-list li')).toHaveLength(0);
  });
});
