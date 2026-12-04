import { configure } from '@testing-library/react-native';

// Full-router renders are slow when Jest runs suites in parallel; the default
// 1 s wait for findBy*/waitFor caused intermittent failures under load.
configure({ asyncUtilTimeout: 5000 });
jest.setTimeout(30_000);
