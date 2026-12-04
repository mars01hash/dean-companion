/** jest.mock replacement for src/core/api/account. */
export const accountApi = {
  register: jest.fn(),
  login: jest.fn(),
  refresh: jest.fn(),
  logout: jest.fn(),
  getMe: jest.fn(),
  updateProfile: jest.fn(),
  updatePreferences: jest.fn(),
  completeOnboarding: jest.fn(),
};
