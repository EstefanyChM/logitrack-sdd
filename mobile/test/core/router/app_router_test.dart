import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/core/router/app_router.dart';
import 'package:logitrack_mobile/core/storage/token_storage.dart';

class RouterMemoryTokenStorage implements TokenStorage {
  String? token;

  @override
  Future<void> saveToken(String token) async {
    this.token = token;
  }

  @override
  Future<String?> readToken() async => token;

  @override
  Future<void> deleteToken() async {
    token = null;
  }
}

void main() {
  group('redirect de sesión', () {
    test('sin sesión, ruta protegida redirige a acceso', () {
      const session = SessionState(isLoading: false, hasToken: false);

      expect(redirectForSession(session, '/orders'), '/access');
    });

    test('con sesión, ruta protegida es accesible', () {
      const session = SessionState(isLoading: false, hasToken: true);

      expect(redirectForSession(session, '/orders'), isNull);
    });

    test('con sesión, acceso redirige a pedidos', () {
      const session = SessionState(isLoading: false, hasToken: true);

      expect(redirectForSession(session, '/access'), '/orders');
    });

    test('sin sesión, acceso permanece accesible', () {
      const session = SessionState(isLoading: false, hasToken: false);

      expect(redirectForSession(session, '/access'), isNull);
    });

    test('no crea ciclos de redirección', () {
      const noSession = SessionState(isLoading: false, hasToken: false);
      const withSession = SessionState(isLoading: false, hasToken: true);

      expect(redirectForSession(noSession, '/access'), isNull);
      expect(redirectForSession(noSession, '/orders'), '/access');
      expect(redirectForSession(withSession, '/orders'), isNull);
      expect(redirectForSession(withSession, '/access'), '/orders');
    });

    test('el router puede crearse sin ejecutar la aplicación', () {
      final router = createAppRouter(
        const SessionState(isLoading: false, hasToken: false),
      );

      expect(router, isNotNull);
      router.dispose();
    });

    test('appRouterProvider conserva la misma instancia al cambiar la sesión',
        () async {
      final storage = RouterMemoryTokenStorage();
      final container = ProviderContainer(
        overrides: [
          tokenStorageProvider.overrideWithValue(storage),
        ],
      );
      addTearDown(container.dispose);

      final router = container.read(appRouterProvider);
      await container.read(sessionProvider.future);

      expect(container.read(appRouterProvider), same(router));

      await container.read(sessionProvider.notifier).setToken('token');
      expect(container.read(appRouterProvider), same(router));

      await container.read(sessionProvider.notifier).clearToken();
      expect(container.read(appRouterProvider), same(router));
    });

    test('la sesión pasa de ausente a presente y viceversa', () async {
      final storage = RouterMemoryTokenStorage();
      final container = ProviderContainer(
        overrides: [
          tokenStorageProvider.overrideWithValue(storage),
        ],
      );
      addTearDown(container.dispose);

      await container.read(sessionProvider.future);
      var session = container.read(sessionProvider).value!;
      expect(redirectForSession(session, '/orders'), '/access');

      await container.read(sessionProvider.notifier).setToken('token');
      session = container.read(sessionProvider).value!;
      expect(session.hasToken, isTrue);
      expect(redirectForSession(session, '/orders'), isNull);

      await container.read(sessionProvider.notifier).clearToken();
      session = container.read(sessionProvider).value!;
      expect(session.hasToken, isFalse);
      expect(redirectForSession(session, '/orders'), '/access');
    });
  });
}
