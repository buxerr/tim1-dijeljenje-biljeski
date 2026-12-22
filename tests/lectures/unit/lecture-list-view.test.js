import { readFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { beforeEach, describe, expect, it } from 'vitest';
import { createLectureListView } from '../../../lecture-list-view.js';

// Popis se testira na stvarnom HTML-u stranice lectures.html.
const html = await readFile(resolve(import.meta.dirname, '../../../lectures.html'), 'utf8');
const body = html.match(/<body>([\s\S]*)<\/body>/)[1];

const $ = (selector) => document.querySelector(selector);
const items = () => [...document.querySelectorAll('#lecture-list li')];

describe('createLectureListView', () => {
  let view;

  beforeEach(() => {
    document.body.innerHTML = body;
    view = createLectureListView(document);
  });

  it('shows the empty note and no items for an empty list', () => {
    view.show([]);

    expect(items()).toHaveLength(0);
    expect($('#no-lectures').hidden).toBe(false);
  });

  it('shows each lecture with its course name and hides the empty note', () => {
    view.show([
      { name: 'Uvod u UML', courseName: 'Programsko inženjerstvo' },
      { name: 'Relacijski model', courseName: 'Baze podataka' },
    ]);

    expect(items().map((item) => [item.querySelector('strong').textContent, item.querySelector('span').textContent]))
      .toEqual([
        ['Uvod u UML', 'Programsko inženjerstvo'],
        ['Relacijski model', 'Baze podataka'],
      ]);
    expect($('#no-lectures').hidden).toBe(true);
  });

  it('shows a notice when the course of a lecture is missing', () => {
    view.show([{ name: 'Uvod u UML', courseName: null }]);

    expect(items()[0].querySelector('span').textContent).toBe('Predmet nije pronađen');
  });

  it('replaces the previous items on every call', () => {
    view.show([{ name: 'Staro', courseName: 'PI' }]);
    view.show([{ name: 'Novo', courseName: 'PI' }]);

    expect(items().map((item) => item.querySelector('strong').textContent)).toEqual(['Novo']);
  });

  it('shows names as text, not as HTML', () => {
    view.show([{ name: '<img src=x>', courseName: '<b>PI</b>' }]);

    expect($('#lecture-list img')).toBeNull();
    expect($('#lecture-list b')).toBeNull();
    expect(items()[0].querySelector('strong').textContent).toBe('<img src=x>');
  });

  it('uses the global document by default', () => {
    createLectureListView().show([{ name: 'Uvod', courseName: 'PI' }]);

    expect(items()).toHaveLength(1);
  });
});
