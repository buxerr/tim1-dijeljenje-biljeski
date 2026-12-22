import { describe, expect, it, vi } from 'vitest';
import {
  createDefaultIdGenerator,
  createTimestampIdGenerator,
  createUuidIdGenerator,
} from '../../../course-id.js';

describe('createUuidIdGenerator', () => {
  it('returns the value from crypto.randomUUID on every call', () => {
    const randomUUID = vi.fn().mockReturnValueOnce('id-1').mockReturnValueOnce('id-2');
    const generator = createUuidIdGenerator({ randomUUID });

    expect(generator.next()).toBe('id-1');
    expect(generator.next()).toBe('id-2');
    expect(randomUUID).toHaveBeenCalledTimes(2);
  });

  it('uses the global crypto object by default', () => {
    expect(createUuidIdGenerator().next()).toMatch(/^[0-9a-f-]{36}$/);
  });
});

describe('createTimestampIdGenerator', () => {
  it('builds the id from the current time and a random suffix', () => {
    vi.spyOn(Date, 'now').mockReturnValue(36);
    vi.spyOn(Math, 'random').mockReturnValue(0.5);

    expect(createTimestampIdGenerator().next()).toBe('10' + (0.5).toString(36).slice(2, 8));

    vi.restoreAllMocks();
  });

  it('returns non-empty, unique text ids', () => {
    const generator = createTimestampIdGenerator();
    const ids = new Set(Array.from({ length: 100 }, () => generator.next()));

    expect(ids.size).toBe(100);
    ids.forEach((id) => expect(id).toMatch(/^[0-9a-z]+$/));
  });
});

describe('createDefaultIdGenerator', () => {
  it('chooses the UUID generator when randomUUID is available', () => {
    const randomUUID = vi.fn(() => 'uuid-value');

    expect(createDefaultIdGenerator({ randomUUID }).next()).toBe('uuid-value');
    expect(randomUUID).toHaveBeenCalledOnce();
  });

  it.each([
    ['crypto without randomUUID', {}],
    ['missing crypto', null],
  ])('falls back to the timestamp generator for %s', (_label, cryptoRef) => {
    expect(createDefaultIdGenerator(cryptoRef).next()).toMatch(/^[0-9a-z]+$/);
  });
});
