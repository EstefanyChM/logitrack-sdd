import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../storage/token_storage.dart';

class SessionState {
  const SessionState({
    required this.isLoading,
    required this.hasToken,
  });

  const SessionState.loading()
      : isLoading = true,
        hasToken = false;

  final bool isLoading;
  final bool hasToken;
}

class SessionNotifier extends AsyncNotifier<SessionState> {
  @override
  Future<SessionState> build() async {
    final tokenStorage = ref.read(tokenStorageProvider);
    final token = await tokenStorage.readToken();
    return SessionState(
      isLoading: false,
      hasToken: token != null && token.isNotEmpty,
    );
  }

  Future<void> setToken(String token) async {
    state = const AsyncLoading<SessionState>();
    final tokenStorage = ref.read(tokenStorageProvider);
    await tokenStorage.saveToken(token);
    state = AsyncData(
      SessionState(isLoading: false, hasToken: token.isNotEmpty),
    );
  }

  Future<void> clearToken() async {
    state = const AsyncLoading<SessionState>();
    final tokenStorage = ref.read(tokenStorageProvider);
    await tokenStorage.deleteToken();
    state = const AsyncData(
      SessionState(isLoading: false, hasToken: false),
    );
  }
}

final sessionProvider =
    AsyncNotifierProvider<SessionNotifier, SessionState>(SessionNotifier.new);

String? redirectForSession(SessionState session, String location) {
  if (session.isLoading) {
    return null;
  }

  if (!session.hasToken && location == '/orders') {
    return '/access';
  }

  if (session.hasToken && location == '/access') {
    return '/orders';
  }

  if (location == '/') {
    return session.hasToken ? '/orders' : '/access';
  }

  return null;
}

GoRouter createAppRouter(SessionState session) {
  return GoRouter(
    initialLocation: '/',
    redirect: (context, state) {
      return redirectForSession(session, state.uri.path);
    },
    routes: <RouteBase>[
      GoRoute(
        path: '/access',
        builder: (context, state) {
          return const ColoredBox(
            color: Color(0xFFFFFFFF),
            child: Center(child: Text('Acceso requerido')),
          );
        },
      ),
      GoRoute(
        path: '/orders',
        builder: (context, state) {
          return const ColoredBox(
            color: Color(0xFFFFFFFF),
            child: Center(child: Text('Pedidos')),
          );
        },
      ),
    ],
  );
}

final appRouterProvider = Provider<GoRouter>((ref) {
  final session = ref.watch(sessionProvider);
  final sessionState = session.value ??
      const SessionState(isLoading: true, hasToken: false);
  return createAppRouter(sessionState);
});
