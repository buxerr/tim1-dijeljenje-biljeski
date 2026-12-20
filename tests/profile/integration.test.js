import { readFile } from 'node:fs/promises';
import { JSDOM } from 'jsdom';
import { afterAll, describe, expect, it } from 'vitest';
import { createProfileController } from '../../profile-controller.js';
import { createProfileRepository } from '../../profile-repository.js';
import { createProfileValidator } from '../../profile-validation.js';
import { createProfileView } from '../../profile-view.js';

const baseUrl = process.env.PROFILE_TEST_BASE_URL;
const html = await readFile(new URL('../../index.html', import.meta.url), 'utf8');
const doms = [];

function makePage() {
  const dom = new JSDOM(html, { url: baseUrl });
  doms.push(dom);
  const view = createProfileView(dom.window.document);
  const repository = createProfileRepository((path, options) => fetch(new URL(path, baseUrl), options));
  const controller = createProfileController({ view, repository, validator: createProfileValidator() });
  return { dom, view, controller };
}

async function waitFor(assertion) {
  for (let attempt = 0; attempt < 80; attempt += 1) {
    try {
      assertion();
      return;
    } catch (error) {
      if (attempt === 79) throw error;
      await new Promise((resolve) => setTimeout(resolve, 25));
    }
  }
}

function submit(dom, values) {
  const { document, Event } = dom.window;
  document.querySelector('[name="fullName"]').value = values.fullName;
  document.querySelector('[name="email"]').value = values.email;
  document.querySelector('[name="studyProgram"]').value = values.studyProgram;
  document.querySelector('#profile-form').dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
}

afterAll(() => doms.forEach((dom) => dom.window.close()));

describe('profile UI connected to the running API and SQLite database', () => {
  it('creates, edits, and reloads a profile through real HTTP requests', async () => {
    expect(baseUrl, 'the integration runner should provide the real API URL').toBeTruthy();
    const firstPage = makePage();
    firstPage.controller.initialize();
    await waitFor(() => expect(firstPage.dom.window.document.querySelector('#profile-form').hidden).toBe(false));

    submit(firstPage.dom, {
      fullName: 'Niko Filipić',
      email: 'niko@student.hr',
      studyProgram: 'Programsko inženjerstvo',
    });
    await waitFor(() => expect(firstPage.dom.window.document.querySelector('#profile-view').hidden).toBe(false));
    expect(firstPage.dom.window.document.querySelector('#profile-view-title').textContent).toBe('Niko Filipić');

    firstPage.dom.window.document.querySelector('#edit-profile').click();
    await waitFor(() => expect(firstPage.dom.window.document.querySelector('#profile-form').hidden).toBe(false));
    submit(firstPage.dom, {
      fullName: 'Niko Filipić (ažurirano)',
      email: 'niko@student.hr',
      studyProgram: 'Programsko inženjerstvo',
    });
    await waitFor(() => expect(firstPage.dom.window.document.querySelector('#profile-view-title').textContent)
      .toBe('Niko Filipić (ažurirano)'));

    const reloadedPage = makePage();
    reloadedPage.controller.initialize();
    await waitFor(() => expect(reloadedPage.dom.window.document.querySelector('#profile-view').hidden).toBe(false));
    expect(reloadedPage.dom.window.document.querySelector('#profile-view-title').textContent)
      .toBe('Niko Filipić (ažurirano)');
    expect(reloadedPage.dom.window.document.querySelector('#profile-view-email').textContent)
      .toBe('niko@student.hr');
  });
});
