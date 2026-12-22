import { readFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { createLectureFormView } from '../../../lecture-form-view.js';

// Prikaz se testira na stvarnom HTML-u stranice lectures.html.
const html = await readFile(resolve(import.meta.dirname, '../../../lectures.html'), 'utf8');
const body = html.match(/<body>([\s\S]*)<\/body>/)[1];

const $ = (selector) => document.querySelector(selector);
const optionValues = () => [...$('#course-select').options].map((option) => option.value);
const pi = { id: 'pi', name: 'Programsko inženjerstvo' };
const bp = { id: 'bp', name: 'Baze podataka' };

function submit() {
  const event = new Event('submit', { bubbles: true, cancelable: true });
  $('#lecture-form').dispatchEvent(event);
  return event;
}

describe('createLectureFormView', () => {
  let view;

  beforeEach(() => {
    document.body.innerHTML = body;
    view = createLectureFormView(document);
  });

  it('shows the form and hides the note when courses exist', () => {
    view.setCoursesAvailable(true);

    expect($('#lecture-form').hidden).toBe(false);
    expect($('#no-courses').hidden).toBe(true);
  });

  it('hides the form and shows the note when there are no courses', () => {
    view.setCoursesAvailable(true);
    view.setCoursesAvailable(false);

    expect($('#lecture-form').hidden).toBe(true);
    expect($('#no-courses').hidden).toBe(false);
  });

  it('lists courses after the placeholder option, with names as text', () => {
    view.showCourses([pi, { id: 'x', name: '<b>HTML</b>' }]);

    const options = [...$('#course-select').options];
    expect(options.map((option) => [option.value, option.textContent])).toEqual([
      ['', 'Odaberi predmet'],
      ['pi', 'Programsko inženjerstvo'],
      ['x', '<b>HTML</b>'],
    ]);
    expect($('#course-select').querySelector('b')).toBeNull();
    expect($('#course-select').value).toBe('');
  });

  it('keeps the selected course when the list is refreshed and still contains it', () => {
    view.showCourses([pi, bp]);
    $('#course-select').value = 'bp';

    view.showCourses([bp, pi]);

    expect(optionValues()).toEqual(['', 'bp', 'pi']);
    expect($('#course-select').value).toBe('bp');
  });

  it('falls back to the placeholder when the selected course disappears', () => {
    view.showCourses([pi, bp]);
    $('#course-select').value = 'bp';

    view.showCourses([pi]);

    expect(optionValues()).toEqual(['', 'pi']);
    expect($('#course-select').value).toBe('');
  });

  it('passes the trimmed name and selected course to the handler and prevents reload', () => {
    const handler = vi.fn();
    view.onSubmit(handler);
    view.showCourses([pi]);
    $('#lecture-name').value = '  Uvod u UML  ';
    $('#course-select').value = 'pi';

    const event = submit();

    expect(handler).toHaveBeenCalledWith({ name: 'Uvod u UML', courseId: 'pi' });
    expect(event.defaultPrevented).toBe(true);
  });

  it('passes empty values when nothing is entered', () => {
    const handler = vi.fn();
    view.onSubmit(handler);
    $('#lecture-name').value = '   ';

    submit();

    expect(handler).toHaveBeenCalledWith({ name: '', courseId: '' });
  });

  it('shows errors and success messages with the matching style', () => {
    view.showSuccess('Spremljeno.');
    expect($('#form-message').textContent).toBe('Spremljeno.');
    expect($('#form-message').classList.contains('is-success')).toBe(true);

    view.showError('Unesi naziv predavanja.');
    expect($('#form-message').textContent).toBe('Unesi naziv predavanja.');
    expect($('#form-message').classList.contains('is-success')).toBe(false);
  });

  it('reset clears the inputs', () => {
    view.showCourses([pi]);
    $('#lecture-name').value = 'Uvod u UML';
    $('#course-select').value = 'pi';

    view.reset();

    expect($('#lecture-name').value).toBe('');
    expect($('#course-select').value).toBe('');
  });

  it('uses the global document by default', () => {
    const defaultView = createLectureFormView();
    defaultView.setCoursesAvailable(true);

    expect($('#lecture-form').hidden).toBe(false);
  });
});
