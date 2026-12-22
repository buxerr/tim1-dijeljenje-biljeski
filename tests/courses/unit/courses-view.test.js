import { readFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { createCoursesView } from '../../../courses-view.js';

// Prikaz se testira na stvarnom HTML-u stranice courses.html.
const html = await readFile(resolve(import.meta.dirname, '../../../courses.html'), 'utf8');
const body = html.match(/<body>([\s\S]*)<\/body>/)[1];

const $ = (selector) => document.querySelector(selector);
const pi = { id: 'pi', name: 'Programsko inženjerstvo' };
const bp = { id: 'bp', name: 'Baze podataka' };

describe('createCoursesView', () => {
  let view;

  beforeEach(() => {
    document.body.innerHTML = body;
    view = createCoursesView(document);
  });

  it('passes the trimmed course name to the submit handler and prevents page reload', () => {
    const handler = vi.fn();
    view.onSubmit(handler);
    $('#course-name').value = '  Programsko inženjerstvo  ';

    const event = new Event('submit', { bubbles: true, cancelable: true });
    $('#course-form').dispatchEvent(event);

    expect(handler).toHaveBeenCalledWith('Programsko inženjerstvo');
    expect(event.defaultPrevented).toBe(true);
  });

  it('passes an empty string when the name contains only spaces', () => {
    const handler = vi.fn();
    view.onSubmit(handler);
    $('#course-name').value = '   ';

    $('#course-form').dispatchEvent(new Event('submit', { cancelable: true }));

    expect(handler).toHaveBeenCalledWith('');
  });

  it('shows a message in the status element', () => {
    view.showMessage('Unesi naziv predmeta.');

    expect($('#course-message').textContent).toBe('Unesi naziv predmeta.');
  });

  it('clears the input and the message when the form is reset', () => {
    $('#course-name').value = 'Baze podataka';
    view.showMessage('Greška');

    view.resetForm();

    expect($('#course-name').value).toBe('');
    expect($('#course-message').textContent).toBe('');
  });

  it('shows the empty note when there are no courses', () => {
    view.showCourses([], null, vi.fn());

    expect($('#courses-empty').hidden).toBe(false);
    expect($('#courses-list').children).toHaveLength(0);
  });

  it('renders one button per course and marks only the selected one', () => {
    view.showCourses([pi, bp], 'bp', vi.fn());

    const buttons = [...document.querySelectorAll('#courses-list li > button.course-button')];
    expect($('#courses-empty').hidden).toBe(true);
    expect(buttons.map((button) => button.textContent)).toEqual(['Programsko inženjerstvo', 'Baze podataka']);
    expect(buttons.map((button) => button.type)).toEqual(['button', 'button']);
    expect(buttons.map((button) => button.getAttribute('aria-pressed'))).toEqual(['false', 'true']);
  });

  it('calls onSelect with the course id when a course is clicked', () => {
    const onSelect = vi.fn();
    view.showCourses([pi, bp], null, onSelect);

    document.querySelectorAll('.course-button')[1].click();

    expect(onSelect).toHaveBeenCalledWith('bp');
  });

  it('replaces the previous list instead of appending to it', () => {
    view.showCourses([pi, bp], null, vi.fn());
    view.showCourses([bp], null, vi.fn());

    expect($('#courses-list').children).toHaveLength(1);
  });

  it('shows course names as text, not as HTML', () => {
    view.showCourses([{ id: 'x', name: '<img src=x onerror=alert(1)>' }], null, vi.fn());

    expect($('.course-button').textContent).toBe('<img src=x onerror=alert(1)>');
    expect($('#courses-list img')).toBeNull();
  });

  it('hides the lectures panel when no course is selected', () => {
    view.showLectures(pi, []);
    view.showLectures(undefined, []);

    expect($('#lectures-panel').hidden).toBe(true);
  });

  it('shows the lectures of the selected course', () => {
    view.showLectures(pi, [{ id: 'l1', name: 'Uvod u Scrum' }, { id: 'l2', name: 'UML dijagrami' }]);

    expect($('#lectures-panel').hidden).toBe(false);
    expect($('#lectures-title').textContent).toBe('Predavanja: Programsko inženjerstvo');
    expect($('#lectures-empty').hidden).toBe(true);
    expect([...document.querySelectorAll('#lectures-list li')].map((item) => item.textContent))
      .toEqual(['Uvod u Scrum', 'UML dijagrami']);
  });

  it('shows the empty lectures note for a course without lectures', () => {
    view.showLectures(pi, [{ id: 'l1', name: 'Uvod u Scrum' }]);
    view.showLectures(bp, []);

    expect($('#lectures-title').textContent).toBe('Predavanja: Baze podataka');
    expect($('#lectures-empty').hidden).toBe(false);
    expect($('#lectures-list').children).toHaveLength(0);
  });

  it('uses the global document by default', () => {
    expect(() => createCoursesView().showMessage('OK')).not.toThrow();
    expect($('#course-message').textContent).toBe('OK');
  });
});
