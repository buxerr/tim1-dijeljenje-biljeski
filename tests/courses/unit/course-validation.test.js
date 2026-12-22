import { describe, expect, it, vi } from 'vitest';
import { createCourseValidator } from '../../../course-validation.js';

describe('createCourseValidator', () => {
  it('accepts a non-empty course name with the default rules', () => {
    expect(createCourseValidator().validate('Programsko inženjerstvo')).toEqual([]);
  });

  it('rejects an empty course name with the default rules', () => {
    expect(createCourseValidator().validate('')).toEqual(['Unesi naziv predmeta.']);
  });

  it('runs every supplied rule with the name and keeps only the error messages', () => {
    const required = vi.fn(() => null);
    const tooLong = vi.fn(() => 'Predugo.');
    const noDigits = vi.fn(() => 'Bez brojeva.');

    const errors = createCourseValidator([required, tooLong, noDigits]).validate('PI 1');

    expect(errors).toEqual(['Predugo.', 'Bez brojeva.']);
    [required, tooLong, noDigits].forEach((rule) => expect(rule).toHaveBeenCalledWith('PI 1'));
  });

  it('returns no errors when there are no rules', () => {
    expect(createCourseValidator([]).validate('')).toEqual([]);
  });
});
