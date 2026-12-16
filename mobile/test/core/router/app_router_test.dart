import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/core/router/app_router.dart';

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
  });
}
