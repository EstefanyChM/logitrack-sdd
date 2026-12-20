// This is a basic Flutter widget test.
//
// To perform an interaction with a widget in your test, use the WidgetTester
// utility in the flutter_test package. For example, you can send tap and scroll
// gestures. You can also use WidgetTester to find child widgets in the widget
// tree, read text, and verify that the values of widget properties are correct.

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

import 'package:logitrack_mobile/core/config/app_config.dart';
import 'package:logitrack_mobile/core/storage/token_storage.dart';
import 'package:logitrack_mobile/main.dart';

class TestTokenStorage implements TokenStorage {
  @override
  Future<void> deleteToken() async {}

  @override
  Future<String?> readToken() async => null;

  @override
  Future<void> saveToken(String token) async {}
}

void main() {
  testWidgets('LogiTrack app builds', (WidgetTester tester) async {
    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          appConfigProvider.overrideWithValue(
            AppConfig(baseUrl: 'http://localhost:5239'),
          ),
          tokenStorageProvider.overrideWithValue(TestTokenStorage()),
        ],
        child: const LogiTrackApp(),
      ),
    );

    await tester.pumpAndSettle();

    expect(find.text('Acceso requerido'), findsOneWidget);
  });
}
