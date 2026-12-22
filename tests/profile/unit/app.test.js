import { describe, expect, it, vi } from 'vitest';

const initialize = vi.fn();
const parts = {
  view: { name: 'profile-view' },
  repository: { name: 'profile-repository' },
  validator: { name: 'profile-validator' },
};

vi.mock('../../../profile-controller.js', () => ({
  createProfileController: vi.fn(() => ({ initialize })),
}));
vi.mock('../../../profile-repository.js', () => ({
  createProfileRepository: vi.fn(() => parts.repository),
}));
vi.mock('../../../profile-validation.js', () => ({
  createProfileValidator: vi.fn(() => parts.validator),
}));
vi.mock('../../../profile-view.js', () => ({
  createProfileView: vi.fn(() => parts.view),
}));

const { createProfileController } = await import('../../../profile-controller.js');
const { createProfileRepository } = await import('../../../profile-repository.js');
const { createProfileValidator } = await import('../../../profile-validation.js');
const { createProfileView } = await import('../../../profile-view.js');

describe('app.js entry point', () => {
  it('wires the profile modules into the controller and initializes it', async () => {
    await import('../../../app.js');

    expect(createProfileView).toHaveBeenCalledWith();
    expect(createProfileRepository).toHaveBeenCalledWith();
    expect(createProfileValidator).toHaveBeenCalledWith();
    expect(createProfileController).toHaveBeenCalledWith({
      view: parts.view,
      repository: parts.repository,
      validator: parts.validator,
    });
    expect(initialize).toHaveBeenCalledOnce();
  });
});
